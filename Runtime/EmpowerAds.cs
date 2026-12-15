using System;
using Empower.MobileAds.Internal;
using UnityEngine;

namespace Empower.MobileAds
{
    /// <summary>
    /// Main entry point for the Empower Mobile Ads SDK in Unity.
    /// All members are static. Internally delegates to a platform-specific
    /// <see cref="IEmpowerAdsPlatform"/> implementation that is auto-detected
    /// on first access.
    /// </summary>
    public static class EmpowerAds
    {
        // ------------------------------------------------------------------ //
        //  Events
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Raised when the SDK has finished initializing and is ready to serve ads.
        /// </summary>
        public static event Action OnSdkReady;

        /// <summary>
        /// Raised when SDK initialization fails. The string parameter contains the error message.
        /// </summary>
        public static event Action<string> OnSdkFailed;

        /// <summary>
        /// Raised when a banner ad's status changes.
        /// Parameters: <c>(AdStatus status, string zoneId)</c>.
        /// </summary>
        public static event Action<AdStatus, string> OnBannerStatusChanged;

        /// <summary>
        /// Raised when an interstitial ad's status changes.
        /// Parameters: <c>(AdStatus status, string zoneId)</c>.
        /// </summary>
        public static event Action<AdStatus, string> OnInterstitialStatusChanged;

        /// <summary>
        /// Raised when a rewarded ad's status changes.
        /// Parameters: <c>(AdStatus status, string zoneId)</c>.
        /// </summary>
        public static event Action<AdStatus, string> OnRewardedStatusChanged;

        /// <summary>
        /// Raised when an app-open ad's status changes.
        /// Parameters: <c>(AdStatus status, string zoneId)</c>.
        /// </summary>
        public static event Action<AdStatus, string> OnAppOpenStatusChanged;

        /// <summary>
        /// Raised when a preroll ad's status changes.
        /// Parameters: <c>(AdStatus status, string zoneId)</c>.
        /// </summary>
        public static event Action<AdStatus, string> OnPrerollStatusChanged;

        /// <summary>
        /// Raised for preroll lifecycle events.
        /// Parameters: <c>(string eventName, string zoneId, string error)</c>.
        /// </summary>
        public static event Action<string, string, string> OnPrerollEvent;

        /// <summary>
        /// Raised once for every paid ad impression, with the revenue the ad network reports
        /// for it. Banner, native, interstitial, rewarded and app open ads served by Google or
        /// AppLovin MAX raise it; a refreshing banner raises it once per paid refresh. Preroll
        /// video never raises it. Subscribe before <see cref="Initialize"/> so no impression is
        /// missed. Android only for now.
        /// </summary>
        public static event Action<EmpowerAdRevenue> OnAdRevenuePaid;

        // ------------------------------------------------------------------ //
        //  Platform singleton
        // ------------------------------------------------------------------ //

        private static IEmpowerAdsPlatform s_platform;
        private static readonly object s_lock = new object();

        /// <summary>
        /// Returns the platform implementation, creating it on first access.
        /// The platform is selected at compile time via Unity preprocessor directives.
        /// Event listeners are wired up immediately so callers can subscribe
        /// to events before <see cref="Initialize"/> is called.
        /// </summary>
        private static IEmpowerAdsPlatform Platform
        {
            get
            {
                if (s_platform == null)
                {
                    lock (s_lock)
                    {
                        if (s_platform == null)
                        {
                            s_platform = CreatePlatform();
                            WireEventListeners(s_platform);
                        }
                    }
                }
                return s_platform;
            }
        }

        /// <summary>
        /// Instantiates the correct platform implementation based on the current
        /// build target.
        /// </summary>
        private static IEmpowerAdsPlatform CreatePlatform()
        {
#if UNITY_EDITOR
            Debug.Log("[EmpowerAds] Running in Unity Editor - using editor stub platform.");
            return new EmpowerAdsPlatformEditor();
#elif UNITY_ANDROID
            Debug.Log("[EmpowerAds] Running on Android - using Android platform.");
            return new EmpowerAdsPlatformAndroid();
#elif UNITY_IOS
            Debug.Log("[EmpowerAds] Running on iOS - using iOS platform.");
            return new EmpowerAdsPlatformIOS();
#else
            Debug.LogWarning("[EmpowerAds] Unsupported platform. Falling back to editor stub.");
            return new EmpowerAdsPlatformEditor();
#endif
        }

        /// <summary>
        /// Registers forwarding listeners on the given platform instance so
        /// that native callbacks are re-raised through the static C# events.
        /// </summary>
        private static void WireEventListeners(IEmpowerAdsPlatform platform)
        {
            platform.SetSdkReadyListener(
                onReady:  () => OnSdkReady?.Invoke(),
                onFailed: (error) => OnSdkFailed?.Invoke(error)
            );

            platform.SetBannerStatusListener(
                (status, zoneId) => OnBannerStatusChanged?.Invoke(status, zoneId)
            );

            platform.SetInterstitialStatusListener(
                (status, zoneId) => OnInterstitialStatusChanged?.Invoke(status, zoneId)
            );

            platform.SetRewardedStatusListener(
                (status, zoneId) => OnRewardedStatusChanged?.Invoke(status, zoneId)
            );

            platform.SetAppOpenStatusListener(
                (status, zoneId) => OnAppOpenStatusChanged?.Invoke(status, zoneId)
            );

            platform.SetPrerollStatusListener(
                (status, zoneId) => OnPrerollStatusChanged?.Invoke(status, zoneId)
            );

            platform.SetPrerollEventListener(
                (eventName, zoneId, error) => OnPrerollEvent?.Invoke(eventName, zoneId, error)
            );

            platform.SetAdRevenueListener(
                (revenue) => OnAdRevenuePaid?.Invoke(revenue)
            );
        }

        // ------------------------------------------------------------------ //
        //  SDK Lifecycle
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Initializes the Empower Ads SDK with the given configuration.
        /// This must be called before loading or showing any ads.
        /// </summary>
        /// <param name="config">
        /// The <see cref="EmpowerAdsConfig"/> containing the app ad identifier
        /// and optional settings such as debug mode, log level, and privacy mode.
        /// </param>
        /// <param name="onComplete">
        /// Optional callback invoked when initialization finishes.
        /// <c>true</c> indicates success; <c>false</c> indicates failure.
        /// </param>
        public static void Initialize(EmpowerAdsConfig config, Action<bool> onComplete = null)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            Platform.Initialize(config, onComplete);
        }

        /// <summary>
        /// Returns <c>true</c> if the SDK has been successfully initialized.
        /// </summary>
        /// <returns><c>true</c> when the SDK is initialized and ready; otherwise <c>false</c>.</returns>
        public static bool IsSdkInitialized()
        {
            return Platform.IsSdkInitialized();
        }

        /// <summary>
        /// Shuts down the SDK and releases all resources.
        /// After calling this, <see cref="Initialize"/> must be called again
        /// before the SDK can be used.
        /// </summary>
        public static void Shutdown()
        {
            Platform.Shutdown();
        }

        // ------------------------------------------------------------------ //
        //  Settings
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Enables or disables all ad serving. When disabled, no ads will be
        /// loaded or shown until re-enabled.
        /// </summary>
        /// <param name="disabled"><c>true</c> to disable ads; <c>false</c> to enable.</param>
        public static void SetAdsDisabled(bool disabled)
        {
            Platform.SetAdsDisabled(disabled);
        }

        /// <summary>
        /// Enables or disables SDK debug mode.
        /// When enabled the SDK emits additional diagnostic logging.
        /// </summary>
        /// <param name="enabled"><c>true</c> to enable debug mode.</param>
        public static void SetDebugMode(bool enabled)
        {
            Platform.SetDebugMode(enabled);
        }

        /// <summary>
        /// Sets the log verbosity level for the SDK.
        /// </summary>
        /// <param name="level">The desired <see cref="EmpowerLogLevel"/>.</param>
        public static void SetLogLevel(EmpowerLogLevel level)
        {
            Platform.SetLogLevel(level);
        }

        // ------------------------------------------------------------------ //
        //  Privacy / Consent
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Requests user consent for personalized advertising.
        /// </summary>
        /// <param name="onComplete">
        /// Callback invoked when the consent flow finishes.
        /// <c>true</c> if consent was granted; <c>false</c> otherwise.
        /// </param>
        public static void RequestConsent(Action<bool> onComplete = null)
        {
            Platform.RequestConsent(onComplete);
        }

        /// <summary>
        /// Returns <c>true</c> if a privacy options form is required to be shown
        /// to the user under applicable regulations.
        /// </summary>
        /// <returns><c>true</c> when the privacy options form should be presented.</returns>
        public static bool IsPrivacyOptionsRequired()
        {
            return Platform.IsPrivacyOptionsRequired();
        }

        /// <summary>
        /// Displays the privacy options form so the user can update their consent
        /// preferences.
        /// </summary>
        /// <param name="onComplete">
        /// Callback invoked when the form is dismissed.
        /// <c>true</c> if the user accepted; <c>false</c> otherwise.
        /// </param>
        public static void ShowPrivacyOptionsForm(Action<bool> onComplete = null)
        {
            Platform.ShowPrivacyOptionsForm(onComplete);
        }

        // ------------------------------------------------------------------ //
        //  Interstitial Ads
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading an interstitial ad for the specified zone.
        /// Listen to <see cref="OnInterstitialStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void LoadInterstitialAd(string zoneId)
        {
            Platform.LoadInterstitialAd(zoneId);
        }

        /// <summary>
        /// Shows a previously loaded interstitial ad for the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void ShowInterstitial(string zoneId)
        {
            Platform.ShowInterstitial(zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Rewarded Ads
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading a rewarded ad for the specified zone.
        /// Listen to <see cref="OnRewardedStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void LoadRewardedAd(string zoneId)
        {
            Platform.LoadRewardedAd(zoneId);
        }

        /// <summary>
        /// Shows a previously loaded rewarded ad for the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        /// <param name="customData">Optional. Sent with the server side reward callback of AdMob,
        /// Ad Manager and AppLovin MAX, as <c>custom_data</c> or <c>{CUSTOM_DATA}</c>. Keep it under
        /// 8 KB and keep <c>&amp;</c> and <c>+</c> out of it.</param>
        public static void ShowRewarded(string zoneId, string customData = null)
        {
            if (customData == null)
                Platform.ShowRewarded(zoneId);
            else
                Platform.ShowRewarded(zoneId, customData);
        }

        // ------------------------------------------------------------------ //
        //  App Open Ads
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading an app-open ad for the specified zone.
        /// Listen to <see cref="OnAppOpenStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void LoadAppOpenAd(string zoneId)
        {
            Platform.LoadAppOpenAd(zoneId);
        }

        /// <summary>
        /// Shows a previously loaded app-open ad for the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void ShowAppOpen(string zoneId)
        {
            Platform.ShowAppOpen(zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Variant / Ext / Screen tracking
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Sets the variant of the ad configuration at runtime, to serve different ads on
        /// different screens or to different groups of players. Banners on screen update to the
        /// new configuration. Android only for now.
        /// </summary>
        /// <param name="variant">The variant string. Pass an empty string to clear it.</param>
        /// <param name="onApplied">
        /// Optional. Runs once the ads of the new variant are ready, so a zone that is new to this
        /// variant can be loaded. It does not run when the call is made before
        /// <see cref="Initialize"/>, while ads are disabled or while the game is in the background;
        /// the value is stored and used by the next configuration request. It also does not run
        /// when the request fails or when another of these calls follows before the request went
        /// out, in which case only the callback of the last call runs. On iOS, where the call does
        /// nothing yet, it runs at once.
        /// </param>
        public static void SetVariant(string variant, Action onApplied = null)
        {
            Platform.SetVariant(variant ?? "", onApplied);
        }

        /// <summary>
        /// Sets the ext string of the ad configuration at runtime. Works like
        /// <see cref="SetVariant"/>. Android only for now.
        /// </summary>
        /// <param name="ext">The ext string, for example <c>level=3</c>. Pass an empty string to clear it.</param>
        /// <param name="onApplied">Optional. See <see cref="SetVariant"/>.</param>
        public static void SetExt(string ext, Action onApplied = null)
        {
            Platform.SetExt(ext ?? "", onApplied);
        }

        /// <summary>
        /// Sets the variant and the ext together when a screen opens, with a single configuration
        /// request. Unlike <see cref="SetExt"/>, values in <paramref name="ext"/> may contain
        /// commas, for example <c>rec=a,b&amp;cat=post</c>. Android only for now.
        /// </summary>
        /// <param name="variant">The variant string. Pass an empty string to clear it.</param>
        /// <param name="ext">The ext string. Pass an empty string to clear it.</param>
        /// <param name="onApplied">Optional. See <see cref="SetVariant"/>.</param>
        public static void SetScreenInfo(string variant, string ext, Action onApplied = null)
        {
            Platform.SetScreenInfo(variant ?? "", ext ?? "", onApplied);
        }

        /// <summary>
        /// Reports a screen view to Empower. A Unity game runs in one Android Activity, so the SDK
        /// cannot see scene or menu changes by itself. Call this when a new screen opens. Safe to
        /// call before <see cref="Initialize"/>. Android only for now.
        /// </summary>
        /// <param name="screenName">A stable name for the screen, for example <c>main_menu</c>.</param>
        public static void TrackScreenView(string screenName)
        {
            if (string.IsNullOrEmpty(screenName)) return;
            Platform.TrackScreenView(screenName);
        }

        // ------------------------------------------------------------------ //
        //  Banner Ads
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading a banner ad for the specified zone.
        /// The banner is placed at the given screen position with the specified dimensions.
        /// Listen to <see cref="OnBannerStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier (accepts <see cref="EmpowerZoneId"/> via implicit conversion).</param>
        /// <param name="position">Where to place the banner on screen.</param>
        /// <param name="width">Banner width in density-independent pixels. Default is 320.</param>
        /// <param name="height">Banner height in density-independent pixels. Default is 50.</param>
        public static void LoadBannerAd(string zoneId, BannerPosition position, int width = 320, int height = 50)
        {
            Platform.LoadBannerAd(zoneId, width, height, (int)position, null, (int)BannerReportPosition.Default);
        }

        /// <summary>
        /// Begins loading a banner ad with targeting parameters and, optionally, a position for
        /// the report flag. Listen to <see cref="OnBannerStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier (accepts <see cref="EmpowerZoneId"/> via implicit conversion).</param>
        /// <param name="position">Where to place the banner on screen.</param>
        /// <param name="width">Banner width in density-independent pixels. 0 fills the screen width.</param>
        /// <param name="height">Banner height in density-independent pixels.</param>
        /// <param name="customParameters">
        /// Targeting sent with Google banner requests, for example
        /// <c>category=sports&amp;section=news</c>. Pass null for none. The zone keeps the
        /// parameters for its refreshes. Android only for now.
        /// </param>
        /// <param name="reportPosition">Where the report flag is shown. Android only for now.</param>
        public static void LoadBannerAd(string zoneId, BannerPosition position, int width, int height,
            string customParameters, BannerReportPosition reportPosition = BannerReportPosition.Default)
        {
            Platform.LoadBannerAd(zoneId, width, height, (int)position, customParameters, (int)reportPosition);
        }

        /// <summary>
        /// Begins loading a banner ad for the specified zone at the bottom of the screen (default).
        /// Listen to <see cref="OnBannerStatusChanged"/> for load results.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier (accepts <see cref="EmpowerZoneId"/> via implicit conversion).</param>
        /// <param name="width">Banner width in density-independent pixels. Default is 320.</param>
        /// <param name="height">Banner height in density-independent pixels. Default is 50.</param>
        public static void LoadBannerAd(string zoneId, int width = 320, int height = 50)
        {
            Platform.LoadBannerAd(zoneId, width, height, (int)BannerPosition.BottomCenter, null, (int)BannerReportPosition.Default);
        }

        /// <summary>
        /// Pauses a currently active banner ad in the specified zone.
        /// The banner view is hidden but not destroyed, allowing a fast resume. A paused
        /// banner requests no new ads until it is resumed.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void PauseBannerZone(string zoneId)
        {
            Platform.PauseBannerZone(zoneId);
        }

        /// <summary>
        /// Resumes a previously paused banner ad in the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void ResumeBannerZone(string zoneId)
        {
            Platform.ResumeBannerZone(zoneId);
        }

        /// <summary>
        /// Destroys the banner ad in the specified zone, releasing its resources.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void DestroyBannerZone(string zoneId)
        {
            Platform.DestroyBannerZone(zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Preroll Ads
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading a preroll (pre-video) ad for the specified zone.
        /// Listen to <see cref="OnPrerollStatusChanged"/> and <see cref="OnPrerollEvent"/>
        /// for lifecycle updates.
        /// On Android the video renders in a native full-width 16:9 overlay centered on the
        /// screen; Unity UI beneath that strip does not receive touches until
        /// <see cref="DestroyPreroll"/> removes it.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        /// <param name="contentUrl">The URL of the video content that will play after the preroll.</param>
        /// <param name="muted">
        /// <c>true</c> to start the preroll muted; <c>false</c> for audio enabled.
        /// Default is <c>false</c>.
        /// </param>
        public static void LoadPrerollAd(string zoneId, string contentUrl, bool muted = false)
        {
            Platform.LoadPrerollAd(zoneId, contentUrl, muted);
        }

        /// <summary>
        /// Pauses a currently playing preroll ad in the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void PausePreroll(string zoneId)
        {
            Platform.PausePreroll(zoneId);
        }

        /// <summary>
        /// Resumes a previously paused preroll ad in the specified zone.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void ResumePreroll(string zoneId)
        {
            Platform.ResumePreroll(zoneId);
        }

        /// <summary>
        /// Destroys the preroll ad in the specified zone, releasing its resources.
        /// </summary>
        /// <param name="zoneId">The ad zone identifier.</param>
        public static void DestroyPreroll(string zoneId)
        {
            Platform.DestroyPreroll(zoneId);
        }
    }
}
