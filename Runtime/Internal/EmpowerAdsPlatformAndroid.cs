#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Empower.MobileAds.Internal
{
    /// <summary>
    /// Android implementation of <see cref="IEmpowerAdsPlatform"/>.
    /// Communicates with the native Java bridge class
    /// <c>net.empower.mobile.ads.unity.EmpowerAdsBridge</c> via <see cref="AndroidJavaClass"/>.
    /// Asynchronous callbacks from Java arrive via <c>UnitySendMessage</c> targeting
    /// the <see cref="EmpowerAdsCallbackReceiver"/> GameObject, which routes them
    /// back to this class through <see cref="HandleNativeMessage"/>.
    /// </summary>
    internal class EmpowerAdsPlatformAndroid : IEmpowerAdsPlatform
    {
        private const string Tag = "[EmpowerAds-Android]";
        private const string BridgeClass = "net.empower.mobile.ads.unity.EmpowerAdsBridge";

        private readonly AndroidJavaClass _bridge;

        // Callbacks for async operations
        private Action<bool> _initCallback;
        private Action<bool> _consentCallback;
        private Action<bool> _privacyFormCallback;

        // Event listeners
        private Action _onSdkReady;
        private Action<string> _onSdkFailed;
        private Action<AdStatus, string> _bannerListener;
        private Action<AdStatus, string> _interstitialListener;
        private Action<AdStatus, string> _rewardedListener;
        private Action<AdStatus, string> _appOpenListener;
        private Action<AdStatus, string> _prerollListener;
        private Action<string, string, string> _prerollEventListener;
        private Action<EmpowerAdRevenue> _adRevenueListener;

        // SetVariant / SetExt / SetScreenInfo callbacks waiting for the native side, by request id.
        // 0 means "no callback" to the bridge, so ids start at 1.
        private readonly Dictionary<int, Action> _appliedCallbacks = new Dictionary<int, Action>();
        private int _nextAppliedRequestId = 1;
        private const int MaxAppliedCallbacks = 16;

        public EmpowerAdsPlatformAndroid()
        {
            try
            {
                _bridge = new AndroidJavaClass(BridgeClass);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} Failed to load bridge class {BridgeClass}. " +
                               $"Native ads will be unavailable: {e.Message}");
            }

            // Create and register the callback receiver GameObject.
            EmpowerAdsCallbackReceiver.CreateInstance(this);
        }

        // ------------------------------------------------------------------ //
        //  Native call helpers
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Invoke a static, void-returning bridge method. Returns <c>false</c> (without throwing)
        /// when the bridge is unavailable or the call fails, so callers can react deterministically.
        /// </summary>
        private bool Call(string method, params object[] args)
        {
            if (_bridge == null)
            {
                Debug.LogWarning($"{Tag} {method} ignored: bridge unavailable.");
                return false;
            }

            try
            {
                _bridge.CallStatic(method, args);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} {method} failed: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Invoke a static bridge method returning <typeparamref name="T"/>, yielding
        /// <paramref name="fallback"/> when the bridge is unavailable or the call fails.
        /// </summary>
        private T CallResult<T>(string method, T fallback, params object[] args)
        {
            if (_bridge == null)
            {
                Debug.LogWarning($"{Tag} {method} ignored: bridge unavailable.");
                return fallback;
            }

            try
            {
                return _bridge.CallStatic<T>(method, args);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} {method} failed: {e.Message}");
                return fallback;
            }
        }

        // ------------------------------------------------------------------ //
        //  SDK Lifecycle
        // ------------------------------------------------------------------ //

        public void Initialize(EmpowerAdsConfig config, Action<bool> onComplete)
        {
            _initCallback = onComplete;

            // Register a mock appview interceptor (if provided) BEFORE init so the SDK's OkHttp
            // client is built with it and the canned response is served for the appview request.
            if (!string.IsNullOrEmpty(config.MockAppViewJson))
            {
                Call("registerMockAppView", config.MockAppViewJson);
            }

            bool dispatched = Call("initialize",
                config.AppAdIdentifier,
                config.DebugMode,
                config.LogLevel.ToNativeString(),
                config.PrivacyMode.ToNativeString(),
                config.Variant ?? "",
                config.Ext ?? "");

            // The success/failure result normally arrives async via OnSdkReady/OnSdkFailed.
            // If the call could not even be dispatched, resolve the callback now.
            if (!dispatched)
            {
                _initCallback?.Invoke(false);
                _initCallback = null;
            }
        }

        public bool IsSdkInitialized()
        {
            return CallResult("isSdkInitialized", false);
        }

        public void Shutdown()
        {
            _appliedCallbacks.Clear();
            Call("shutdown");
        }

        // ------------------------------------------------------------------ //
        //  Settings
        // ------------------------------------------------------------------ //

        public void SetAdsDisabled(bool disabled)
        {
            Call("setAdsDisabled", disabled);
        }

        public void SetDebugMode(bool enabled)
        {
            Call("setDebugMode", enabled);
        }

        public void SetLogLevel(EmpowerLogLevel level)
        {
            Call("setLogLevel", level.ToNativeString());
        }

        // ------------------------------------------------------------------ //
        //  Variant / Ext / Screen tracking
        // ------------------------------------------------------------------ //

        public void SetVariant(string variant, Action onApplied)
        {
            int requestId = RegisterAppliedCallback(onApplied);
            if (!Call("setVariant", variant ?? "", requestId)) _appliedCallbacks.Remove(requestId);
        }

        public void SetExt(string ext, Action onApplied)
        {
            int requestId = RegisterAppliedCallback(onApplied);
            if (!Call("setExt", ext ?? "", requestId)) _appliedCallbacks.Remove(requestId);
        }

        public void SetScreenInfo(string variant, string ext, Action onApplied)
        {
            int requestId = RegisterAppliedCallback(onApplied);
            if (!Call("setScreenInfo", variant ?? "", ext ?? "", requestId)) _appliedCallbacks.Remove(requestId);
        }

        public void TrackScreenView(string screenName)
        {
            Call("trackScreenView", screenName ?? "");
        }

        private int RegisterAppliedCallback(Action onApplied)
        {
            if (onApplied == null) return 0;
            int requestId = _nextAppliedRequestId++;
            if (_nextAppliedRequestId == int.MaxValue) _nextAppliedRequestId = 1;

            // The native SDK does not answer every call: one made before init, while ads are
            // disabled or in the background, one whose request fails and one replaced by a later
            // call never report back. Drop the oldest waiting callbacks so they do not pile up.
            if (_appliedCallbacks.Count >= MaxAppliedCallbacks)
            {
                int oldest = int.MaxValue;
                foreach (int id in _appliedCallbacks.Keys)
                    if (id < oldest) oldest = id;
                _appliedCallbacks.Remove(oldest);
            }

            _appliedCallbacks[requestId] = onApplied;
            return requestId;
        }

        // ------------------------------------------------------------------ //
        //  Privacy / Consent
        // ------------------------------------------------------------------ //

        public void RequestConsent(Action<bool> onComplete)
        {
            _consentCallback = onComplete;

            if (!Call("requestConsent"))
            {
                _consentCallback?.Invoke(false);
                _consentCallback = null;
            }
        }

        public bool IsPrivacyOptionsRequired()
        {
            return CallResult("isPrivacyOptionsRequired", false);
        }

        public void ShowPrivacyOptionsForm(Action<bool> onComplete)
        {
            _privacyFormCallback = onComplete;

            if (!Call("showPrivacyOptionsForm"))
            {
                _privacyFormCallback?.Invoke(false);
                _privacyFormCallback = null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Interstitial Ads
        // ------------------------------------------------------------------ //

        public void LoadInterstitialAd(string zoneId)
        {
            Call("loadInterstitialAd", zoneId);
        }

        public void ShowInterstitial(string zoneId)
        {
            Call("showInterstitial", zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Rewarded Ads
        // ------------------------------------------------------------------ //

        public void LoadRewardedAd(string zoneId)
        {
            Call("loadRewardedAd", zoneId);
        }

        public void ShowRewarded(string zoneId)
        {
            Call("showRewarded", zoneId);
        }

        public void ShowRewarded(string zoneId, string customData)
        {
            Call("showRewardedWithCustomData", zoneId, customData);
        }

        // ------------------------------------------------------------------ //
        //  App Open Ads
        // ------------------------------------------------------------------ //

        public void LoadAppOpenAd(string zoneId)
        {
            Call("loadAppOpenAd", zoneId);
        }

        public void ShowAppOpen(string zoneId)
        {
            Call("showAppOpen", zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Banner Ads
        // ------------------------------------------------------------------ //

        public void LoadBannerAd(string zoneId, int width, int height, int position, string customParameters, int reportPosition)
        {
            Call("loadBannerAd", zoneId, width, height, position, customParameters ?? "", reportPosition);
        }

        public void PauseBannerZone(string zoneId)
        {
            Call("pauseBannerZone", zoneId);
        }

        public void ResumeBannerZone(string zoneId)
        {
            Call("resumeBannerZone", zoneId);
        }

        public void DestroyBannerZone(string zoneId)
        {
            Call("destroyBannerZone", zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Preroll Ads
        // ------------------------------------------------------------------ //

        public void LoadPrerollAd(string zoneId, string contentUrl, bool muted)
        {
            Call("loadPrerollAd", zoneId, contentUrl, muted);
        }

        public void PausePreroll(string zoneId)
        {
            Call("pausePreroll", zoneId);
        }

        public void ResumePreroll(string zoneId)
        {
            Call("resumePreroll", zoneId);
        }

        public void DestroyPreroll(string zoneId)
        {
            Call("destroyPreroll", zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Event Registration
        // ------------------------------------------------------------------ //

        public void SetSdkReadyListener(Action onReady, Action<string> onFailed)
        {
            _onSdkReady = onReady;
            _onSdkFailed = onFailed;
        }

        public void SetBannerStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            _bannerListener = onStatusChanged;
        }

        public void SetInterstitialStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            _interstitialListener = onStatusChanged;
        }

        public void SetRewardedStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            _rewardedListener = onStatusChanged;
        }

        public void SetAppOpenStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            _appOpenListener = onStatusChanged;
        }

        public void SetPrerollStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            _prerollListener = onStatusChanged;
        }

        public void SetPrerollEventListener(Action<string, string, string> onEvent)
        {
            _prerollEventListener = onEvent;
        }

        public void SetAdRevenueListener(Action<EmpowerAdRevenue> onAdRevenuePaid)
        {
            _adRevenueListener = onAdRevenuePaid;
        }

        // ------------------------------------------------------------------ //
        //  Native Message Routing
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Called by <see cref="EmpowerAdsCallbackReceiver"/> when the Java bridge
        /// sends a <c>UnitySendMessage</c>. Parses the JSON payload and dispatches
        /// to the appropriate callback or event listener.
        /// </summary>
        /// <param name="methodName">
        /// The method name sent from Java (e.g. "OnSdkReady", "OnBannerStatusChanged").
        /// </param>
        /// <param name="jsonPayload">
        /// The JSON string payload from the native side.
        /// </param>
        internal void HandleNativeMessage(string methodName, string jsonPayload)
        {
            try
            {
                switch (methodName)
                {
                    case "OnSdkReady":
                        _onSdkReady?.Invoke();
                        // SDK ready also counts as a successful initialization.
                        _initCallback?.Invoke(true);
                        _initCallback = null;
                        break;

                    case "OnSdkFailed":
                    {
                        string error = ParseStringField(jsonPayload, "error");
                        _onSdkFailed?.Invoke(error);
                        // SDK failure also means initialization failed.
                        _initCallback?.Invoke(false);
                        _initCallback = null;
                        break;
                    }

                    case "OnConsentComplete":
                    {
                        bool result = ParseBoolField(jsonPayload, "result");
                        _consentCallback?.Invoke(result);
                        _consentCallback = null;
                        break;
                    }

                    case "OnPrivacyFormComplete":
                    {
                        bool result = ParseBoolField(jsonPayload, "result");
                        _privacyFormCallback?.Invoke(result);
                        _privacyFormCallback = null;
                        break;
                    }

                    case "OnBannerStatusChanged":
                    {
                        string statusStr = ParseStringField(jsonPayload, "status");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        AdStatus status = ParseAdStatus(statusStr);
                        _bannerListener?.Invoke(status, zoneId);
                        break;
                    }

                    case "OnInterstitialStatusChanged":
                    {
                        string statusStr = ParseStringField(jsonPayload, "status");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        AdStatus status = ParseAdStatus(statusStr);
                        _interstitialListener?.Invoke(status, zoneId);
                        break;
                    }

                    case "OnRewardedStatusChanged":
                    {
                        string statusStr = ParseStringField(jsonPayload, "status");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        AdStatus status = ParseAdStatus(statusStr);
                        _rewardedListener?.Invoke(status, zoneId);
                        break;
                    }

                    case "OnAppOpenStatusChanged":
                    {
                        string statusStr = ParseStringField(jsonPayload, "status");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        AdStatus status = ParseAdStatus(statusStr);
                        _appOpenListener?.Invoke(status, zoneId);
                        break;
                    }

                    case "OnPrerollStatusChanged":
                    {
                        string statusStr = ParseStringField(jsonPayload, "status");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        AdStatus status = ParseAdStatus(statusStr);
                        _prerollListener?.Invoke(status, zoneId);
                        break;
                    }

                    case "OnPrerollEvent":
                    {
                        string eventName = ParseStringField(jsonPayload, "event");
                        string zoneId = ParseStringField(jsonPayload, "zoneId");
                        string error = ParseStringField(jsonPayload, "error");
                        _prerollEventListener?.Invoke(eventName, zoneId, error);
                        break;
                    }

                    case "OnAdRevenuePaid":
                    {
                        long.TryParse(ParseStringField(jsonPayload, "valueMicros"), out long valueMicros);
                        long.TryParse(ParseStringField(jsonPayload, "eventTimeMillis"), out long eventTimeMillis);
                        var revenue = new EmpowerAdRevenue(
                            ParseStringField(jsonPayload, "adFormat"),
                            ParseStringField(jsonPayload, "zoneId"),
                            ParseStringField(jsonPayload, "provider"),
                            ParseStringField(jsonPayload, "adUnitId"),
                            valueMicros,
                            ParseStringField(jsonPayload, "currencyCode"),
                            eventTimeMillis);
                        _adRevenueListener?.Invoke(revenue);
                        break;
                    }

                    case "OnScreenInfoApplied":
                    {
                        if (int.TryParse(ParseStringField(jsonPayload, "requestId"), out int requestId)
                            && _appliedCallbacks.TryGetValue(requestId, out Action onApplied))
                        {
                            _appliedCallbacks.Remove(requestId);
                            onApplied?.Invoke();
                        }
                        break;
                    }

                    default:
                        Debug.LogWarning($"{Tag} Unknown native message: {methodName}");
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} HandleNativeMessage failed for '{methodName}': {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  JSON Parsing Helpers
        // ------------------------------------------------------------------ //

        // The payloads from the Java bridge are simple flat JSON objects.
        // We use lightweight manual parsing to avoid allocating JsonUtility
        // wrapper classes for each distinct payload shape.

        /// <summary>
        /// Extracts a string value for the given key from a simple JSON object.
        /// Returns an empty string if the key is not found or the payload is malformed.
        /// </summary>
        private static string ParseStringField(string json, string key)
        {
            if (string.IsNullOrEmpty(json))
                return "";

            // Look for "key":"value" or "key": "value"
            string searchKey = "\"" + key + "\"";
            int keyIndex = json.IndexOf(searchKey, StringComparison.Ordinal);
            if (keyIndex < 0)
                return "";

            // Find the colon after the key.
            int colonIndex = json.IndexOf(':', keyIndex + searchKey.Length);
            if (colonIndex < 0)
                return "";

            // Find the opening quote of the value.
            int openQuote = json.IndexOf('"', colonIndex + 1);
            if (openQuote < 0)
                return "";

            // Find the closing quote. A backslash escapes the character after it, so both are
            // skipped together; a quote after an escaped backslash then still ends the value.
            int closeQuote = openQuote + 1;
            while (closeQuote < json.Length && json[closeQuote] != '"')
                closeQuote += json[closeQuote] == '\\' ? 2 : 1;

            if (closeQuote >= json.Length)
                return "";

            return Unescape(json.Substring(openQuote + 1, closeQuote - openQuote - 1));
        }

        // org.json escapes '/' as "\/" (every ad unit id has one) besides quotes and backslashes.
        private static string Unescape(string value)
        {
            if (value.IndexOf('\\') < 0)
                return value;

            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c != '\\' || i + 1 >= value.Length)
                {
                    sb.Append(c);
                    continue;
                }

                char next = value[++i];
                switch (next)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 < value.Length
                            && ushort.TryParse(value.Substring(i + 1, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture, out ushort code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        else
                        {
                            sb.Append('u');
                        }
                        break;
                    default: sb.Append(next); break; // \" \\ \/
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Extracts a boolean value for the given key from a simple JSON object.
        /// Returns <c>false</c> if the key is not found or the payload is malformed.
        /// </summary>
        private static bool ParseBoolField(string json, string key)
        {
            if (string.IsNullOrEmpty(json))
                return false;

            string searchKey = "\"" + key + "\"";
            int keyIndex = json.IndexOf(searchKey, StringComparison.Ordinal);
            if (keyIndex < 0)
                return false;

            // Find the colon after the key.
            int colonIndex = json.IndexOf(':', keyIndex + searchKey.Length);
            if (colonIndex < 0)
                return false;

            // Skip whitespace after the colon and check for "true".
            string remainder = json.Substring(colonIndex + 1).TrimStart();
            return remainder.StartsWith("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Converts a camelCase status string from the native bridge into an
        /// <see cref="AdStatus"/> enum value, falling back to
        /// <see cref="AdStatus.Undefined"/> for unrecognised values.
        /// </summary>
        private static AdStatus ParseAdStatus(string statusStr)
        {
            if (string.IsNullOrEmpty(statusStr))
                return AdStatus.Undefined;

            try
            {
                return AdStatusExtensions.FromString(statusStr);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"{Tag} Unknown AdStatus string: {statusStr}");
                return AdStatus.Undefined;
            }
        }
    }

    // ====================================================================== //
    //  Callback Receiver MonoBehaviour
    // ====================================================================== //

    /// <summary>
    /// Hidden <see cref="MonoBehaviour"/> that receives <c>UnitySendMessage</c>
    /// calls from the Java bridge. The GameObject is created automatically and
    /// marked <c>DontDestroyOnLoad</c> so it persists across scene loads.
    ///
    /// The Java bridge sends messages to a GameObject named
    /// <c>"EmpowerAdsCallbackReceiver"</c>. Each message method receives a JSON
    /// string payload and forwards it to
    /// <see cref="EmpowerAdsPlatformAndroid.HandleNativeMessage"/>.
    /// </summary>
    internal class EmpowerAdsCallbackReceiver : MonoBehaviour
    {
        private static EmpowerAdsCallbackReceiver _instance;
        private static EmpowerAdsPlatformAndroid _platform;

        /// <summary>
        /// Creates the singleton receiver GameObject if it does not already exist.
        /// </summary>
        /// <param name="platform">The Android platform instance to route messages to.</param>
        internal static void CreateInstance(EmpowerAdsPlatformAndroid platform)
        {
            _platform = platform;

            if (_instance != null)
                return;

            var go = new GameObject("EmpowerAdsCallbackReceiver");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            _instance = go.AddComponent<EmpowerAdsCallbackReceiver>();
        }

        // ------------------------------------------------------------------ //
        //  UnitySendMessage targets
        //  Each method below corresponds to a method name passed from
        //  EmpowerAdsBridge.sendMessage() on the Java side.
        // ------------------------------------------------------------------ //

        private void OnSdkReady(string json)
        {
            _platform?.HandleNativeMessage("OnSdkReady", json);
        }

        private void OnSdkFailed(string json)
        {
            _platform?.HandleNativeMessage("OnSdkFailed", json);
        }

        private void OnConsentComplete(string json)
        {
            _platform?.HandleNativeMessage("OnConsentComplete", json);
        }

        private void OnPrivacyFormComplete(string json)
        {
            _platform?.HandleNativeMessage("OnPrivacyFormComplete", json);
        }

        private void OnBannerStatusChanged(string json)
        {
            _platform?.HandleNativeMessage("OnBannerStatusChanged", json);
        }

        private void OnInterstitialStatusChanged(string json)
        {
            _platform?.HandleNativeMessage("OnInterstitialStatusChanged", json);
        }

        private void OnRewardedStatusChanged(string json)
        {
            _platform?.HandleNativeMessage("OnRewardedStatusChanged", json);
        }

        private void OnAppOpenStatusChanged(string json)
        {
            _platform?.HandleNativeMessage("OnAppOpenStatusChanged", json);
        }

        private void OnPrerollStatusChanged(string json)
        {
            _platform?.HandleNativeMessage("OnPrerollStatusChanged", json);
        }

        private void OnPrerollEvent(string json)
        {
            _platform?.HandleNativeMessage("OnPrerollEvent", json);
        }

        private void OnAdRevenuePaid(string json)
        {
            _platform?.HandleNativeMessage("OnAdRevenuePaid", json);
        }

        private void OnScreenInfoApplied(string json)
        {
            _platform?.HandleNativeMessage("OnScreenInfoApplied", json);
        }
    }
}
#endif
