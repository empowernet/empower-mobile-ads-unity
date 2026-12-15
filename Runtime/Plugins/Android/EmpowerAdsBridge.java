package net.empower.mobile.ads.unity;

import android.app.Activity;
import android.app.Application;
import android.os.Bundle;
import android.util.Log;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.FrameLayout;

import androidx.annotation.NonNull;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.Lifecycle;
import androidx.lifecycle.LifecycleOwner;
import androidx.lifecycle.LifecycleRegistry;
import androidx.media3.ui.PlayerView;

import com.unity3d.player.UnityPlayer;

import net.empower.mobile.ads.api.EMAAdRevenue;
import net.empower.mobile.ads.api.EMAConfiguration;
import net.empower.mobile.ads.api.EMAManager;
import net.empower.mobile.ads.api.EMASettings;
import net.empower.mobile.ads.api.LogLevel;
import net.empower.mobile.ads.api.ReportPosition;
import net.empower.mobile.ads.api.listeners.AdStatusListener;
import net.empower.mobile.ads.api.listeners.EMAAdRevenueListener;
import net.empower.mobile.ads.api.listeners.EMASdkReadyListener;
import net.empower.mobile.ads.api.listeners.PrerollAdListener;
import net.empower.mobile.ads.util.AdStatus;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

/**
 * Bridge between Unity C# and the Empower Mobile Ads native Android SDK.
 *
 * <p>All public methods are static and invoked from C# via {@code AndroidJavaClass}. Status events
 * are dispatched back to C# via {@code UnityPlayer.UnitySendMessage} targeting a hidden GameObject
 * named {@value #RECEIVER}. Every status payload carries the {@code zoneId} it belongs to, so the
 * C# layer can route callbacks per zone without any shared mutable state on this side.</p>
 */
public final class EmpowerAdsBridge {

    private static final String TAG = "EmpowerAdsBridge";
    private static final String RECEIVER = "EmpowerAdsCallbackReceiver";

    // Per-zone view state. Banners and prerolls own a native view that must survive between
    // load/pause/resume/destroy calls, so we keep a reference keyed by zoneId.
    private static final Map<String, FrameLayout> bannerContainers = new HashMap<>();
    // The host each banner zone was loaded with: the Activity itself when it has a lifecycle,
    // otherwise the bridge's BannerHost. Pause, resume and destroy must name the same host.
    private static final Map<String, Object> bannerHosts = new HashMap<>();
    private static final Map<String, PlayerView> prerollViews = new HashMap<>();

    // Native SDKs before 5.9.12 held the ready listener weakly; the field keeps it alive on any
    // version.
    private static EMASdkReadyListener sdkReadyListener;

    // The native SDK keeps a status listener strongly only until the load reports READY or FAILED
    // and weakly after that (5.8.1), so that a closed screen is not kept in memory. The listeners
    // here have no other owner: without these references they are collected between the load and
    // the show, and SHOWN, REWARDED and the statuses after them never reach Unity. One listener is
    // kept per format and zone and replaced by the next load of that zone.
    private static final Map<String, AdStatusListener> statusListeners = new HashMap<>();
    private static final Map<String, PrerollAdListener> prerollListeners = new HashMap<>();

    // Lifecycle stand-in for a host Activity that has no lifecycle of its own. See BannerHost.
    private static BannerHost bannerHost;

    private EmpowerAdsBridge() {
        // Utility class; prevent instantiation.
    }

    // ===================================================================== //
    //  SDK Lifecycle
    // ===================================================================== //

    /**
     * Register a mock "appview" response so the SDK runs against canned ad configuration instead of
     * the live backend. Must be called <b>before</b> {@link #initialize}; the C# layer does so when
     * {@code EmpowerAdsConfig.MockAppViewJson} is set. A blank payload is a no-op (live backend).
     *
     * @param json The full appview JSON payload to return for requests whose URL contains "appview".
     */
    public static void registerMockAppView(final String json) {
        if (json == null || json.isEmpty()) return;
        try {
            // addNetworkInterceptor is not @JvmStatic, so it is called on the singleton instance.
            EMAManager.INSTANCE.addNetworkInterceptor(new MockResponseInterceptor(json, "appview"));
            Log.d(TAG, "Registered mock appview interceptor (" + json.length() + " chars)");
        } catch (Exception e) {
            Log.e(TAG, "registerMockAppView exception", e);
        }
    }

    /**
     * Initialise the Empower Mobile Ads SDK.
     *
     * @param appAdIdentifier Application ad identifier registered with Empower.
     * @param debugMode       Whether to enable SDK debug mode.
     * @param logLevel        One of: ALL, DEFAULT, ERROR, WARNING, NONE.
     * @param privacyMode     {@code automatic} runs the consent flow (Google UMP) first and
     *                        starts the SDK when it finishes. Any other value starts the SDK at
     *                        once and leaves consent to {@link #requestConsent()}.
     * @param variant         Optional variant string (the appview {@code v} parameter); may be
     *                        empty or null.
     * @param ext             Optional ext string (the appview {@code ext} parameter); may be
     *                        empty or null.
     */
    public static void initialize(final String appAdIdentifier,
                                  final boolean debugMode,
                                  final String logLevel,
                                  final String privacyMode,
                                  final String variant,
                                  final String ext) {

        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            Log.e(TAG, "initialize: UnityPlayer.currentActivity is null");
            sendMessage("OnSdkFailed", errorJson("UnityPlayer.currentActivity is null"));
            return;
        }

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAConfiguration.Builder builder =
                            new EMAConfiguration.Builder(activity.getApplication(), appAdIdentifier)
                                    .debugMode(debugMode)
                                    .logLevel(parseLogLevel(logLevel));

                    if (variant != null && !variant.isEmpty()) {
                        builder.variant(variant);
                    }
                    if (ext != null && !ext.isEmpty()) {
                        builder.ext(ext);
                    }

                    // Register the ready listener before init, matching the native SDK pattern.
                    // Kept in a static field because EMAManager only holds it weakly.
                    sdkReadyListener = new EMASdkReadyListener() {
                        @Override
                        public void onReady() {
                            Log.d(TAG, "SDK ready");
                            sendMessage("OnSdkReady", "{}");
                        }

                        @Override
                        public void onFailed(Throwable throwable) {
                            String msg = throwable != null ? throwable.getMessage() : "Unknown error";
                            Log.e(TAG, "SDK init failed: " + msg);
                            sendMessage("OnSdkFailed", errorJson(msg));
                        }
                    };
                    EMAManager.setSdkReadyListener(sdkReadyListener);

                    // The SDK drops the revenue listener on shutdown, so it is set on every init.
                    EMAManager.setAdRevenueListener(new EMAAdRevenueListener() {
                        @Override
                        public void onAdRevenuePaid(EMAAdRevenue revenue) {
                            sendMessage("OnAdRevenuePaid", buildAdRevenueJson(revenue));
                        }
                    });

                    final EMAConfiguration configuration = builder.build();
                    if ("automatic".equalsIgnoreCase(privacyMode)) {
                        // The native SDK expects the consent flow to finish before init. The
                        // callback runs whether or not a form was shown, and on errors too.
                        // The consent flow reads the debug setting, which init would only set
                        // afterwards, so it is set here first.
                        EMASettings.INSTANCE.setDebugMode(debugMode);
                        EMAManager.requestConsent(activity, new kotlin.jvm.functions.Function0<kotlin.Unit>() {
                            @Override
                            public kotlin.Unit invoke() {
                                try {
                                    EMAManager.init(configuration);
                                } catch (Exception e) {
                                    Log.e(TAG, "initialize exception", e);
                                    sendMessage("OnSdkFailed", errorJson(e.getMessage()));
                                }
                                return kotlin.Unit.INSTANCE;
                            }
                        });
                    } else {
                        EMAManager.init(configuration);
                    }
                } catch (Exception e) {
                    Log.e(TAG, "initialize exception", e);
                    sendMessage("OnSdkFailed", errorJson(e.getMessage()));
                }
            }
        });
    }

    /**
     * @return {@code true} when the Empower SDK has completed initialisation.
     */
    public static boolean isSdkInitialized() {
        return EMAManager.isSdkInitialized();
    }

    /**
     * Shut down the SDK and release all resources.
     */
    public static void shutdown() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    for (FrameLayout container : bannerContainers.values()) {
                        removeFromParent(container);
                    }
                    bannerContainers.clear();
                    bannerHosts.clear();

                    for (PlayerView playerView : prerollViews.values()) {
                        releasePrerollView(playerView);
                    }
                    prerollViews.clear();

                    EMAManager.shutdown();
                    statusListeners.clear();
                    prerollListeners.clear();
                } catch (Exception e) {
                    Log.e(TAG, "shutdown exception", e);
                }
            }
        });
    }

    // ===================================================================== //
    //  Settings
    // ===================================================================== //

    public static void setAdsDisabled(boolean disabled) {
        EMASettings.INSTANCE.setAdsDisabled(disabled);
    }

    public static void setDebugMode(boolean enabled) {
        EMASettings.INSTANCE.setDebugMode(enabled);
    }

    public static void setLogLevel(String level) {
        EMASettings.INSTANCE.setLogLevel(parseLogLevel(level));
    }

    public static boolean getAdsDisabled() {
        return EMASettings.INSTANCE.isAdsDisabled();
    }

    public static boolean getDebugMode() {
        return EMASettings.INSTANCE.getDebugMode();
    }

    // ===================================================================== //
    //  Variant / Ext / Screen tracking
    // ===================================================================== //

    /**
     * Set the appview variant at runtime. {@code requestId} is echoed back in
     * {@code OnScreenInfoApplied} once the new ads are ready; pass 0 for no callback.
     */
    public static void setVariant(final String variant, final int requestId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.setVariant(variant != null ? variant : "", appliedCallback(requestId));
                } catch (Exception e) {
                    Log.e(TAG, "setVariant exception", e);
                }
            }
        });
    }

    /** Set the appview ext at runtime. See {@link #setVariant}. */
    public static void setExt(final String ext, final int requestId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.setExt(ext != null ? ext : "", appliedCallback(requestId));
                } catch (Exception e) {
                    Log.e(TAG, "setExt exception", e);
                }
            }
        });
    }

    /** Set variant and ext together, with one appview request. See {@link #setVariant}. */
    public static void setScreenInfo(final String variant, final String ext, final int requestId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.setScreenInfo(variant != null ? variant : "", ext != null ? ext : "",
                            appliedCallback(requestId));
                } catch (Exception e) {
                    Log.e(TAG, "setScreenInfo exception", e);
                }
            }
        });
    }

    /** Report a screen view for a screen that is not an Activity of its own, such as a scene. */
    public static void trackScreenView(final String screenName) {
        if (screenName == null || screenName.isEmpty()) return;
        try {
            EMAManager.trackScreenView(screenName);
        } catch (Exception e) {
            Log.e(TAG, "trackScreenView exception", e);
        }
    }

    private static kotlin.jvm.functions.Function0<kotlin.Unit> appliedCallback(final int requestId) {
        if (requestId == 0) return null;
        return new kotlin.jvm.functions.Function0<kotlin.Unit>() {
            @Override
            public kotlin.Unit invoke() {
                JSONObject json = new JSONObject();
                try {
                    json.put("requestId", String.valueOf(requestId));
                } catch (JSONException ignored) {
                    // A String value never throws.
                }
                sendMessage("OnScreenInfoApplied", json.toString());
                return kotlin.Unit.INSTANCE;
            }
        };
    }

    // ===================================================================== //
    //  Privacy / Consent
    // ===================================================================== //

    /**
     * Request user consent for personalised ads via the platform consent form.
     */
    public static void requestConsent() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            sendMessage("OnConsentComplete", boolJson(false));
            return;
        }

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    // Native: requestConsent(activity: Activity, onComplete: () -> Unit)
                    EMAManager.requestConsent(activity, new kotlin.jvm.functions.Function0<kotlin.Unit>() {
                        @Override
                        public kotlin.Unit invoke() {
                            sendMessage("OnConsentComplete", boolJson(true));
                            return kotlin.Unit.INSTANCE;
                        }
                    });
                } catch (Exception e) {
                    Log.e(TAG, "requestConsent exception", e);
                    sendMessage("OnConsentComplete", boolJson(false));
                }
            }
        });
    }

    /**
     * @return {@code true} if the privacy options form is required for this user.
     */
    public static boolean isPrivacyOptionsRequired() {
        Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return false;
        try {
            return EMAManager.isPrivacyOptionsRequired(activity);
        } catch (Exception e) {
            Log.e(TAG, "isPrivacyOptionsRequired exception", e);
            return false;
        }
    }

    /**
     * Show the privacy options form (e.g. for GDPR "manage preferences").
     */
    public static void showPrivacyOptionsForm() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            sendMessage("OnPrivacyFormComplete", boolJson(false));
            return;
        }

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    // Native: showPrivacyOptionsForm(activity: Activity, onDismissed: ((error: String?) -> Unit)?)
                    EMAManager.showPrivacyOptionsForm(activity, new kotlin.jvm.functions.Function1<String, kotlin.Unit>() {
                        @Override
                        public kotlin.Unit invoke(String error) {
                            sendMessage("OnPrivacyFormComplete", boolJson(error == null));
                            return kotlin.Unit.INSTANCE;
                        }
                    });
                } catch (Exception e) {
                    Log.e(TAG, "showPrivacyOptionsForm exception", e);
                    sendMessage("OnPrivacyFormComplete", boolJson(false));
                }
            }
        });
    }

    // ===================================================================== //
    //  Interstitial Ads
    // ===================================================================== //

    /**
     * Request an interstitial ad to be loaded for the given zone.
     */
    public static void loadInterstitialAd(final String zoneId) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.loadInterstitialAd(zoneId, statusListener("interstitial", zoneId));
                } catch (Exception e) {
                    Log.e(TAG, "loadInterstitialAd exception", e);
                    sendAdEvent("OnInterstitialStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    /**
     * Present a previously-loaded interstitial for the given zone.
     */
    public static void showInterstitial(final String zoneId) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.showInterstitial(zoneId, activity, new kotlin.jvm.functions.Function0<kotlin.Unit>() {
                        @Override
                        public kotlin.Unit invoke() {
                            sendAdEvent("OnInterstitialStatusChanged", "closed", zoneId, null, null);
                            return kotlin.Unit.INSTANCE;
                        }
                    });
                } catch (Exception e) {
                    Log.e(TAG, "showInterstitial exception", e);
                    sendAdEvent("OnInterstitialStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    // ===================================================================== //
    //  Rewarded Ads
    // ===================================================================== //

    /**
     * Request a rewarded ad to be loaded for the given zone.
     */
    public static void loadRewardedAd(final String zoneId) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.loadRewardedAd(zoneId, statusListener("rewarded", zoneId));
                } catch (Exception e) {
                    Log.e(TAG, "loadRewardedAd exception", e);
                    sendAdEvent("OnRewardedStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    /**
     * Present a previously-loaded rewarded ad for the given zone. The reward itself is delivered
     * through the {@code rewarded} status on the load listener; this completion callback only
     * signals that the ad was dismissed.
     */
    public static void showRewarded(final String zoneId) {
        showRewardedAd(zoneId, null);
    }

    public static void showRewardedWithCustomData(final String zoneId, final String customData) {
        showRewardedAd(zoneId, customData);
    }

    private static void showRewardedAd(final String zoneId, final String customData) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    kotlin.jvm.functions.Function0<kotlin.Unit> onComplete = new kotlin.jvm.functions.Function0<kotlin.Unit>() {
                        @Override
                        public kotlin.Unit invoke() {
                            sendAdEvent("OnRewardedStatusChanged", "closed", zoneId, null, null);
                            return kotlin.Unit.INSTANCE;
                        }
                    };
                    if (customData != null) {
                        EMAManager.showRewarded(zoneId, activity, customData, onComplete);
                    } else {
                        EMAManager.showRewarded(zoneId, activity, onComplete);
                    }
                } catch (Exception e) {
                    Log.e(TAG, "showRewarded exception", e);
                    sendAdEvent("OnRewardedStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    // ===================================================================== //
    //  App-Open Ads
    // ===================================================================== //

    /**
     * Request an app-open ad to be loaded for the given zone.
     */
    public static void loadAppOpenAd(final String zoneId) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.loadAppOpenAd(zoneId, statusListener("appOpen", zoneId));
                } catch (Exception e) {
                    Log.e(TAG, "loadAppOpenAd exception", e);
                    sendAdEvent("OnAppOpenStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    /**
     * Present a previously-loaded app-open ad for the given zone.
     */
    public static void showAppOpen(final String zoneId) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.showAppOpen(zoneId, activity, new kotlin.jvm.functions.Function0<kotlin.Unit>() {
                        @Override
                        public kotlin.Unit invoke() {
                            sendAdEvent("OnAppOpenStatusChanged", "closed", zoneId, null, null);
                            return kotlin.Unit.INSTANCE;
                        }
                    });
                } catch (Exception e) {
                    Log.e(TAG, "showAppOpen exception", e);
                    sendAdEvent("OnAppOpenStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    // ===================================================================== //
    //  Banner Ads
    // ===================================================================== //

    /**
     * Load a banner ad into a newly created {@link FrameLayout} overlay attached to the Unity
     * activity. Unity has no native view hierarchy of its own, so the bridge creates and positions
     * the container. The container is as tall as the ad on display, since the zone decides the
     * size on the server and a native or fluid ad is taller than a 50dp banner.
     *
     * @param zoneId           Zone identifier for the banner placement.
     * @param width            Container width in density-independent pixels (0 = match_parent).
     * @param height           Smallest container height in density-independent pixels. The
     *                         container grows past it when the ad is taller.
     * @param position         Screen anchor: 0..2 = top row, 3..5 = vertical centre, 6..8 = bottom
     *                         row; within a row, {@code position % 3} selects left / centre / right.
     * @param customParameters Optional targeting for Google banner requests, such as
     *                         {@code category=sports&section=news}; may be empty or null.
     * @param reportPosition   0 keeps the report flag where the zone puts it; 1..8 select a
     *                         {@link ReportPosition} in declaration order.
     */
    public static void loadBannerAd(final String zoneId, final int width, final int height, final int position,
                                    final String customParameters, final int reportPosition) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    // Replace any existing banner for this zone.
                    destroyBannerInternal(zoneId);

                    float density = activity.getResources().getDisplayMetrics().density;
                    int widthPx = width > 0 ? Math.round(width * density) : ViewGroup.LayoutParams.MATCH_PARENT;

                    FrameLayout container = new FrameLayout(activity);
                    FrameLayout.LayoutParams params =
                            new FrameLayout.LayoutParams(widthPx, ViewGroup.LayoutParams.WRAP_CONTENT);
                    params.gravity = gravityFor(position);
                    container.setLayoutParams(params);
                    if (height > 0) container.setMinimumHeight(Math.round(height * density));

                    ViewGroup rootView = activity.findViewById(android.R.id.content);
                    if (rootView == null) {
                        Log.e(TAG, "loadBannerAd: could not find root view");
                        sendAdEvent("OnBannerStatusChanged", "failed", zoneId, null, "Root view not found");
                        return;
                    }
                    applySafeArea(activity, rootView, params);
                    watchForDestroy(activity);
                    rootView.addView(container);
                    bannerContainers.put(zoneId, container);

                    String params2 = customParameters != null && !customParameters.isEmpty() ? customParameters : null;
                    ReportPosition flag = parseReportPosition(reportPosition);

                    // The SDK ties a banner to the lifecycle of its host. A host Activity with a
                    // lifecycle (Unity's GameActivity entry point) is passed as is. The classic
                    // UnityPlayerActivity is a plain android.app.Activity, for which the SDK loads
                    // nothing, so the bridge hosts the banner on a stand-in that follows the
                    // Activity. Both calls deliver status through the listener.
                    if (activity instanceof LifecycleOwner) {
                        bannerHosts.put(zoneId, activity);
                        EMAManager.loadBannerAd(activity, zoneId, container, statusListener("banner", zoneId), params2, flag);
                    } else {
                        BannerHost host = bannerHostFor(activity);
                        bannerHosts.put(zoneId, host);
                        EMAManager.loadBannerAd(host, zoneId, container, statusListener("banner", zoneId), params2, flag);
                    }
                } catch (Exception e) {
                    Log.e(TAG, "loadBannerAd exception", e);
                    sendAdEvent("OnBannerStatusChanged", "failed", zoneId, null, e.getMessage());
                }
            }
        });
    }

    /**
     * Hide a banner zone and stop its refresh timer, so a hidden banner requests no new ads.
     */
    public static void pauseBannerZone(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    Object host = bannerHosts.get(zoneId);
                    if (host instanceof Activity) EMAManager.pauseBannerZone((Activity) host, zoneId);
                    else if (host instanceof Fragment) EMAManager.pauseBannerZone((Fragment) host, zoneId);
                } catch (Exception e) {
                    Log.e(TAG, "pauseBannerZone exception", e);
                }
                FrameLayout container = bannerContainers.get(zoneId);
                if (container != null) container.setVisibility(FrameLayout.GONE);
            }
        });
    }

    /**
     * Show a previously paused banner zone and let it refresh again.
     */
    public static void resumeBannerZone(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                FrameLayout container = bannerContainers.get(zoneId);
                if (container != null) container.setVisibility(FrameLayout.VISIBLE);
                try {
                    Object host = bannerHosts.get(zoneId);
                    if (host instanceof Activity) EMAManager.resumeBannerZone((Activity) host, zoneId);
                    else if (host instanceof Fragment) EMAManager.resumeBannerZone((Fragment) host, zoneId);
                } catch (Exception e) {
                    Log.e(TAG, "resumeBannerZone exception", e);
                }
            }
        });
    }

    /**
     * Destroy the banner for the given zone and remove its container from the view hierarchy.
     */
    public static void destroyBannerZone(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                destroyBannerInternal(zoneId);
            }
        });
    }

    /** Tear down a banner zone (native controller + overlay view). Must run on the UI thread. */
    private static void destroyBannerInternal(String zoneId) {
        try {
            FrameLayout container = bannerContainers.remove(zoneId);
            Object host = bannerHosts.remove(zoneId);
            statusListeners.remove("banner:" + zoneId);
            if (host != null) {
                // The SDK keys a banner under the hash code of the host it was loaded with.
                EMAManager.onDescriptorDestroy(host.hashCode(), zoneId);
            }
            removeFromParent(container);
        } catch (Exception e) {
            Log.e(TAG, "destroyBannerInternal exception", e);
        }
    }

    /**
     * Keep the banner clear of the status bar, the navigation bar and the display cutout, as the
     * iOS bridge does with the safe area. Only the part of an inset that really overlaps the
     * content view becomes a margin, so a window that already lays its content out inside the
     * system bars gets none.
     */
    private static void applySafeArea(Activity activity, ViewGroup rootView, FrameLayout.LayoutParams params) {
        try {
            android.view.View decor = activity.getWindow().getDecorView();
            android.view.WindowInsets insets = decor.getRootWindowInsets();
            if (insets == null || decor.getWidth() == 0 || rootView.getWidth() == 0) return;

            int left = insets.getSystemWindowInsetLeft();
            int top = insets.getSystemWindowInsetTop();
            int right = insets.getSystemWindowInsetRight();
            int bottom = insets.getSystemWindowInsetBottom();
            if (android.os.Build.VERSION.SDK_INT >= 28 && insets.getDisplayCutout() != null) {
                android.view.DisplayCutout cutout = insets.getDisplayCutout();
                left = Math.max(left, cutout.getSafeInsetLeft());
                top = Math.max(top, cutout.getSafeInsetTop());
                right = Math.max(right, cutout.getSafeInsetRight());
                bottom = Math.max(bottom, cutout.getSafeInsetBottom());
            }

            int[] origin = new int[2];
            rootView.getLocationInWindow(origin);
            int leftMargin = Math.max(0, left - origin[0]);
            int topMargin = Math.max(0, top - origin[1]);
            int rightMargin = Math.max(0, right - (decor.getWidth() - origin[0] - rootView.getWidth()));
            int bottomMargin = Math.max(0, bottom - (decor.getHeight() - origin[1] - rootView.getHeight()));
            if ((params.gravity & Gravity.HORIZONTAL_GRAVITY_MASK) == Gravity.CENTER_HORIZONTAL) {
                leftMargin = rightMargin = Math.max(leftMargin, rightMargin);
            }
            if ((params.gravity & Gravity.VERTICAL_GRAVITY_MASK) == Gravity.CENTER_VERTICAL) {
                topMargin = bottomMargin = Math.max(topMargin, bottomMargin);
            }
            params.leftMargin = leftMargin;
            params.topMargin = topMargin;
            params.rightMargin = rightMargin;
            params.bottomMargin = bottomMargin;
        } catch (Exception e) {
            Log.w(TAG, "applySafeArea failed, banner placed without insets", e);
        }
    }

    private static boolean destroyWatcherRegistered;

    /**
     * Drop the views and hosts of an Activity when it is destroyed while the process lives on, as
     * in Unity as a Library or when the Activity is recreated. The SDK releases its own side
     * through the host's lifecycle; without this the maps here would keep the dead Activity.
     */
    private static void watchForDestroy(Activity activity) {
        if (destroyWatcherRegistered) return;
        destroyWatcherRegistered = true;
        activity.getApplication().registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks() {
            @Override public void onActivityCreated(@NonNull Activity a, Bundle b) { }
            @Override public void onActivityStarted(@NonNull Activity a) { }
            @Override public void onActivityResumed(@NonNull Activity a) { }
            @Override public void onActivityPaused(@NonNull Activity a) { }
            @Override public void onActivityStopped(@NonNull Activity a) { }
            @Override public void onActivitySaveInstanceState(@NonNull Activity a, @NonNull Bundle b) { }

            @Override
            public void onActivityDestroyed(@NonNull Activity a) {
                java.util.Iterator<Map.Entry<String, FrameLayout>> banners = bannerContainers.entrySet().iterator();
                while (banners.hasNext()) {
                    Map.Entry<String, FrameLayout> entry = banners.next();
                    if (entry.getValue().getContext() != a) continue;
                    bannerHosts.remove(entry.getKey());
                    statusListeners.remove("banner:" + entry.getKey());
                    removeFromParent(entry.getValue());
                    banners.remove();
                }
                java.util.Iterator<Map.Entry<String, PlayerView>> prerolls = prerollViews.entrySet().iterator();
                while (prerolls.hasNext()) {
                    Map.Entry<String, PlayerView> entry = prerolls.next();
                    if (entry.getValue().getContext() != a) continue;
                    statusListeners.remove("preroll:" + entry.getKey());
                    prerollListeners.remove(entry.getKey());
                    releasePrerollView(entry.getValue());
                    prerolls.remove();
                }
            }
        });
    }

    /** Returns the stand-in host for {@code activity}, creating it on first use. */
    private static BannerHost bannerHostFor(Activity activity) {
        if (bannerHost == null || bannerHost.activity != activity) {
            if (bannerHost != null) bannerHost.release();
            bannerHost = new BannerHost(activity);
        }
        return bannerHost;
    }

    /**
     * Lifecycle stand-in for a host Activity that is not a {@link LifecycleOwner}.
     *
     * <p>It is a {@link Fragment} only in type. It is never added to a FragmentManager, which a
     * plain Activity does not have. The SDK's Fragment call reads the lifecycle of its host and
     * nothing else, and it is the call that takes a status listener for a host other than an
     * Activity. The lifecycle here follows the Activity through
     * {@link Application.ActivityLifecycleCallbacks}, so banners stop refreshing while the game is
     * in the background and are released when the Activity is destroyed.</p>
     */
    private static final class BannerHost extends Fragment implements Application.ActivityLifecycleCallbacks {

        final Activity activity;
        private final LifecycleRegistry registry;

        BannerHost(Activity activity) {
            this.activity = activity;
            this.registry = new LifecycleRegistry(this);
            // Unity runs C# only while the player is resumed, so a call that reaches the bridge
            // comes from a resumed Activity.
            registry.setCurrentState(Lifecycle.State.RESUMED);
            activity.getApplication().registerActivityLifecycleCallbacks(this);
        }

        @NonNull
        @Override
        public Lifecycle getLifecycle() {
            // The Fragment constructor runs before the field is set.
            return registry != null ? registry : super.getLifecycle();
        }

        void release() {
            activity.getApplication().unregisterActivityLifecycleCallbacks(this);
            if (registry.getCurrentState() != Lifecycle.State.DESTROYED) {
                registry.setCurrentState(Lifecycle.State.DESTROYED);
            }
        }

        private void moveTo(Activity changed, Lifecycle.Event event) {
            if (changed != activity) return;
            if (registry.getCurrentState() == Lifecycle.State.DESTROYED) return;
            registry.handleLifecycleEvent(event);
        }

        @Override public void onActivityCreated(@NonNull Activity a, Bundle b) { }
        @Override public void onActivityStarted(@NonNull Activity a) { moveTo(a, Lifecycle.Event.ON_START); }
        @Override public void onActivityResumed(@NonNull Activity a) { moveTo(a, Lifecycle.Event.ON_RESUME); }
        @Override public void onActivityPaused(@NonNull Activity a) { moveTo(a, Lifecycle.Event.ON_PAUSE); }
        @Override public void onActivityStopped(@NonNull Activity a) { moveTo(a, Lifecycle.Event.ON_STOP); }
        @Override public void onActivitySaveInstanceState(@NonNull Activity a, @NonNull Bundle b) { }

        @Override
        public void onActivityDestroyed(@NonNull Activity a) {
            if (a != activity) return;
            release();
            if (bannerHost == this) bannerHost = null;
        }
    }

    // ===================================================================== //
    //  Preroll Ads (video pre-roll using Media3 PlayerView)
    // ===================================================================== //

    /**
     * Load a preroll ad for the given zone, wrapping the provided content URL.
     *
     * @param zoneId     Zone identifier for the preroll placement.
     * @param contentUrl URL of the video content to wrap with a preroll.
     * @param muted      Whether playback should start muted.
     */
    public static void loadPrerollAd(final String zoneId, final String contentUrl, final boolean muted) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    // Replace any existing preroll for this zone.
                    PlayerView existing = prerollViews.remove(zoneId);
                    if (existing != null) releasePrerollView(existing);

                    // Full-width 16:9 strip centered on screen rather than MATCH_PARENT both ways:
                    // the video letterboxes into this area anyway, and a fullscreen PlayerView
                    // consumes every touch, leaving the Unity UI beneath it unreachable.
                    PlayerView playerView = new PlayerView(activity);
                    int stripHeight = Math.round(
                            activity.getResources().getDisplayMetrics().widthPixels * 9f / 16f);
                    playerView.setLayoutParams(new FrameLayout.LayoutParams(
                            ViewGroup.LayoutParams.MATCH_PARENT,
                            stripHeight,
                            Gravity.CENTER));

                    ViewGroup rootView = activity.findViewById(android.R.id.content);
                    if (rootView == null) {
                        Log.e(TAG, "loadPrerollAd: could not find root view");
                        sendPrerollEvent("onAdFailed", zoneId, "Root view not found");
                        return;
                    }
                    watchForDestroy(activity);
                    rootView.addView(playerView);
                    prerollViews.put(zoneId, playerView);

                    EMAManager.loadPrerollAd(zoneId, playerView, contentUrl, muted,
                            prerollListener(zoneId), statusListener("preroll", zoneId));
                } catch (Exception e) {
                    Log.e(TAG, "loadPrerollAd exception", e);
                    sendPrerollEvent("onAdFailed", zoneId, e.getMessage());
                }
            }
        });
    }

    /**
     * Pause preroll playback for the given zone.
     */
    public static void pausePreroll(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.pausePreroll(zoneId);
                } catch (Exception e) {
                    Log.e(TAG, "pausePreroll exception", e);
                }
            }
        });
    }

    /**
     * Resume preroll playback for the given zone.
     */
    public static void resumePreroll(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.resumePreroll(zoneId);
                } catch (Exception e) {
                    Log.e(TAG, "resumePreroll exception", e);
                }
            }
        });
    }

    /**
     * Destroy the preroll for the given zone and clean up the PlayerView.
     */
    public static void destroyPreroll(final String zoneId) {
        runOnUi(new Runnable() {
            @Override
            public void run() {
                try {
                    EMAManager.destroyPreroll(zoneId);
                    statusListeners.remove("preroll:" + zoneId);
                    prerollListeners.remove(zoneId);
                    PlayerView playerView = prerollViews.remove(zoneId);
                    if (playerView != null) releasePrerollView(playerView);
                } catch (Exception e) {
                    Log.e(TAG, "destroyPreroll exception", e);
                }
            }
        });
    }

    // ===================================================================== //
    //  Listeners
    // ===================================================================== //

    /**
     * Create an {@link AdStatusListener} bound to a single zone and keep it in
     * {@link #statusListeners}. Each load passes its own instance,
     * so the {@code zoneId} is captured here and echoed back to Unity with every status change — no
     * shared mutable state, so concurrent loads across zones never cross wires.
     *
     * <p>The SDK only invokes the callback matching the format the listener was registered for, but
     * all are implemented so one factory serves every format. For banners the SDK supplies the
     * authoritative {@code zoneId} and {@code adUnitId}, so those are used directly.</p>
     */
    private static AdStatusListener statusListener(String format, final String zoneId) {
        AdStatusListener listener = new AdStatusListener() {
            @Override
            public void bannerStatusChanged(AdStatus status, String bannerZoneId, String adUnitId) {
                sendAdEvent("OnBannerStatusChanged", normalizeStatus(status), bannerZoneId, adUnitId, null);
            }

            @Override
            public void empowerInterstitialStatusChanged(AdStatus status) {
                sendAdEvent("OnInterstitialStatusChanged", normalizeStatus(status), zoneId, null, null);
            }

            @Override
            public void rewardedStatusChanged(AdStatus status) {
                sendAdEvent("OnRewardedStatusChanged", normalizeStatus(status), zoneId, null, null);
            }

            @Override
            public void empowerAppOpenStatusChanged(AdStatus status) {
                sendAdEvent("OnAppOpenStatusChanged", normalizeStatus(status), zoneId, null, null);
            }

            @Override
            public void prerollStatusChanged(AdStatus status) {
                sendAdEvent("OnPrerollStatusChanged", normalizeStatus(status), zoneId, null, null);
            }
        };
        statusListeners.put(format + ":" + zoneId, listener);
        return listener;
    }

    /**
     * Create a per-zone {@link PrerollAdListener} that forwards playback events to Unity.
     */
    private static PrerollAdListener prerollListener(final String zoneId) {
        PrerollAdListener listener = new PrerollAdListener() {
            @Override
            public void onAdReady() {
                sendPrerollEvent("onAdReady", zoneId, null);
            }

            @Override
            public void onAdStarted() {
                sendPrerollEvent("onAdStarted", zoneId, null);
            }

            @Override
            public void onAdCompleted() {
                sendPrerollEvent("onAdCompleted", zoneId, null);
            }

            @Override
            public void onAdSkipped() {
                sendPrerollEvent("onAdSkipped", zoneId, null);
            }

            @Override
            public void onAdFailed(String error) {
                sendPrerollEvent("onAdFailed", zoneId, error);
            }

            @Override
            public void onAdClicked() {
                sendPrerollEvent("onAdClicked", zoneId, null);
            }
        };
        prerollListeners.put(zoneId, listener);
        return listener;
    }

    // ===================================================================== //
    //  Message Dispatch
    // ===================================================================== //

    private static void sendMessage(final String method, final String payload) {
        try {
            UnityPlayer.UnitySendMessage(RECEIVER, method, payload != null ? payload : "{}");
        } catch (Exception e) {
            Log.e(TAG, "UnitySendMessage failed for " + method, e);
        }
    }

    private static void sendAdEvent(String method, String status, String zoneId, String adUnitId, String error) {
        sendMessage(method, buildAdEventJson(status, zoneId, adUnitId, error));
    }

    private static void sendPrerollEvent(String event, String zoneId, String error) {
        sendMessage("OnPrerollEvent", buildPrerollEventJson(event, zoneId, error));
    }

    // ===================================================================== //
    //  JSON Helpers
    // ===================================================================== //

    private static String buildAdEventJson(String status, String zoneId, String adUnitId, String error) {
        JSONObject json = new JSONObject();
        try {
            json.put("status", status != null ? status : "");
            if (zoneId != null) json.put("zoneId", zoneId);
            if (adUnitId != null) json.put("adUnitId", adUnitId);
            if (error != null) json.put("error", error);
        } catch (JSONException e) {
            Log.e(TAG, "buildAdEventJson exception", e);
            return "{\"status\":\"" + (status != null ? status : "") + "\"}";
        }
        return json.toString();
    }

    private static String buildPrerollEventJson(String event, String zoneId, String error) {
        JSONObject json = new JSONObject();
        try {
            json.put("event", event != null ? event : "");
            if (zoneId != null) json.put("zoneId", zoneId);
            if (error != null) json.put("error", error);
        } catch (JSONException e) {
            Log.e(TAG, "buildPrerollEventJson exception", e);
            return "{\"event\":\"" + (event != null ? event : "") + "\"}";
        }
        return json.toString();
    }

    private static String buildAdRevenueJson(EMAAdRevenue revenue) {
        JSONObject json = new JSONObject();
        try {
            json.put("adFormat", revenue.getAdFormat().getValue());
            json.put("zoneId", revenue.getZoneId());
            json.put("provider", revenue.getProvider().getValue());
            json.put("adUnitId", revenue.getAdUnitId());
            // Sent as text: a JSON number above 2^53 loses digits in some parsers.
            json.put("valueMicros", String.valueOf(revenue.getValueMicros()));
            json.put("currencyCode", revenue.getCurrencyCode());
            json.put("eventTimeMillis", String.valueOf(revenue.getEventTimeMillis()));
        } catch (JSONException e) {
            Log.e(TAG, "buildAdRevenueJson exception", e);
        }
        return json.toString();
    }

    private static String errorJson(String message) {
        JSONObject json = new JSONObject();
        try {
            json.put("error", message != null ? message : "Unknown error");
        } catch (JSONException e) {
            return "{\"error\":\"Unknown error\"}";
        }
        return json.toString();
    }

    private static String boolJson(boolean value) {
        JSONObject json = new JSONObject();
        try {
            json.put("result", value);
        } catch (JSONException e) {
            return "{\"result\":" + value + "}";
        }
        return json.toString();
    }

    // ===================================================================== //
    //  Misc Helpers
    // ===================================================================== //

    /** Run {@code action} on the Unity activity's UI thread, if an activity is available. */
    private static void runOnUi(Runnable action) {
        Activity activity = UnityPlayer.currentActivity;
        if (activity != null) activity.runOnUiThread(action);
    }

    /** Map a 0..8 banner position index to a {@link Gravity} flag combination. */
    private static int gravityFor(int position) {
        int vGravity;
        if (position <= 2)      vGravity = Gravity.TOP;
        else if (position <= 5) vGravity = Gravity.CENTER_VERTICAL;
        else                    vGravity = Gravity.BOTTOM;

        int hGravity;
        switch (position % 3) {
            case 0:  hGravity = Gravity.START; break;
            case 2:  hGravity = Gravity.END; break;
            default: hGravity = Gravity.CENTER_HORIZONTAL; break;
        }
        return vGravity | hGravity;
    }

    /** Map 1..8 to a {@link ReportPosition} in declaration order; anything else is {@code null}. */
    private static ReportPosition parseReportPosition(int value) {
        ReportPosition[] values = ReportPosition.values();
        return value >= 1 && value <= values.length ? values[value - 1] : null;
    }

    /**
     * Convert a native {@link AdStatus} (UPPER_SNAKE_CASE, e.g. {@code WILL_LEAVE},
     * {@code COMPLETE_PLAYING}) into the camelCase string the C# layer parses
     * (e.g. {@code willLeave}, {@code completePlaying}).
     */
    private static String normalizeStatus(AdStatus status) {
        if (status == null) return "undefined";

        String[] parts = status.name().toLowerCase(Locale.US).split("_");
        if (parts.length == 0) return "undefined";

        StringBuilder sb = new StringBuilder(parts[0]);
        for (int i = 1; i < parts.length; i++) {
            if (parts[i].isEmpty()) continue;
            sb.append(Character.toUpperCase(parts[i].charAt(0)));
            if (parts[i].length() > 1) sb.append(parts[i].substring(1));
        }
        return sb.toString();
    }

    /**
     * Parse a log-level string into the native {@link LogLevel} enum.
     * Falls back to {@link LogLevel#DEFAULT} for unrecognised values.
     */
    private static LogLevel parseLogLevel(String level) {
        if (level == null || level.isEmpty()) return LogLevel.DEFAULT;

        switch (level.toUpperCase(Locale.US)) {
            case "ALL":     return LogLevel.ALL;
            case "ERROR":   return LogLevel.ERROR;
            case "WARNING": return LogLevel.WARNING;
            case "NONE":    return LogLevel.NONE;
            case "DEFAULT": return LogLevel.DEFAULT;
            default:
                Log.w(TAG, "Unknown log level '" + level + "', falling back to DEFAULT");
                return LogLevel.DEFAULT;
        }
    }

    /** Detach a view from its parent, if any. */
    private static void removeFromParent(android.view.View view) {
        if (view == null) return;
        try {
            ViewGroup parent = (ViewGroup) view.getParent();
            if (parent != null) parent.removeView(view);
        } catch (Exception e) {
            Log.e(TAG, "removeFromParent exception", e);
        }
    }

    /** Detach a preroll PlayerView and release its player reference. */
    private static void releasePrerollView(PlayerView playerView) {
        if (playerView == null) return;
        try {
            removeFromParent(playerView);
            playerView.setPlayer(null);
        } catch (Exception e) {
            Log.e(TAG, "releasePrerollView exception", e);
        }
    }
}
