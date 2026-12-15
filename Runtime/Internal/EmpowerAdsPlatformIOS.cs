#if UNITY_IOS
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Empower.MobileAds.Internal
{
    /// <summary>
    /// iOS implementation of <see cref="IEmpowerAdsPlatform"/>.
    /// Communicates with the native Objective-C bridge functions via P/Invoke
    /// (<see cref="DllImportAttribute"/> with <c>"__Internal"</c>).
    /// Asynchronous callbacks from the native side arrive via <c>UnitySendMessage</c>
    /// targeting the <see cref="EmpowerAdsCallbackReceiverIOS"/> GameObject, which
    /// routes them back to this class through <see cref="HandleNativeMessage"/>.
    /// </summary>
    internal class EmpowerAdsPlatformIOS : IEmpowerAdsPlatform
    {
        private const string Tag = "[EmpowerAds-iOS]";

        // ------------------------------------------------------------------ //
        //  P/Invoke Declarations
        // ------------------------------------------------------------------ //

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_Initialize(
            string appAdIdentifier, bool debugMode, string logLevel,
            string privacyMode, string variant);

        [DllImport("__Internal")]
        private static extern bool _EmpowerAds_IsSdkInitialized();

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_Shutdown();

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_SetAdsDisabled(bool disabled);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_SetNonPersonalizedAds(bool nonPersonalized);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_SetDebugMode(bool enabled);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_SetLogLevel(string level);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_RequestConsent();

        [DllImport("__Internal")]
        private static extern bool _EmpowerAds_IsPrivacyOptionsRequired();

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ShowPrivacyOptionsForm();

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_LoadInterstitialAd(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ShowInterstitial(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_LoadRewardedAd(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ShowRewarded(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ShowRewardedWithCustomData(string zoneId, string customData);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_LoadAppOpenAd(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ShowAppOpen(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_LoadBannerAd(string zoneId, int width, int height, int position);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_PauseBannerZone(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ResumeBannerZone(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_DestroyBannerZone(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_LoadPrerollAd(string zoneId, string contentUrl, bool muted);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_PausePreroll(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_ResumePreroll(string zoneId);

        [DllImport("__Internal")]
        private static extern void _EmpowerAds_DestroyPreroll(string zoneId);

        // ------------------------------------------------------------------ //
        //  Callbacks and Listeners
        // ------------------------------------------------------------------ //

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

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //

        public EmpowerAdsPlatformIOS()
        {
            // Create and register the callback receiver GameObject.
            EmpowerAdsCallbackReceiverIOS.CreateInstance(this);
        }

        // ------------------------------------------------------------------ //
        //  SDK Lifecycle
        // ------------------------------------------------------------------ //

        public void Initialize(EmpowerAdsConfig config, Action<bool> onComplete)
        {
            _initCallback = onComplete;

            try
            {
                _EmpowerAds_Initialize(
                    config.AppAdIdentifier,
                    config.DebugMode,
                    config.LogLevel.ToNativeString(),
                    config.PrivacyMode.ToNativeString(),
                    config.Variant ?? "");
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} Initialize failed: {e.Message}");
                _initCallback?.Invoke(false);
                _initCallback = null;
            }
        }

        public bool IsSdkInitialized()
        {
            try
            {
                return _EmpowerAds_IsSdkInitialized();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} IsSdkInitialized failed: {e.Message}");
                return false;
            }
        }

        public void Shutdown()
        {
            try
            {
                _EmpowerAds_Shutdown();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} Shutdown failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Settings
        // ------------------------------------------------------------------ //

        public void SetAdsDisabled(bool disabled)
        {
            try
            {
                _EmpowerAds_SetAdsDisabled(disabled);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} SetAdsDisabled failed: {e.Message}");
            }
        }

        public void SetNonPersonalizedAds(bool nonPersonalized)
        {
            try
            {
                _EmpowerAds_SetNonPersonalizedAds(nonPersonalized);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} SetNonPersonalizedAds failed: {e.Message}");
            }
        }

        public void SetDebugMode(bool enabled)
        {
            try
            {
                _EmpowerAds_SetDebugMode(enabled);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} SetDebugMode failed: {e.Message}");
            }
        }

        public void SetLogLevel(EmpowerLogLevel level)
        {
            try
            {
                _EmpowerAds_SetLogLevel(level.ToNativeString());
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} SetLogLevel failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Privacy / Consent
        // ------------------------------------------------------------------ //

        public void RequestConsent(Action<bool> onComplete)
        {
            _consentCallback = onComplete;

            try
            {
                _EmpowerAds_RequestConsent();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} RequestConsent failed: {e.Message}");
                _consentCallback?.Invoke(false);
                _consentCallback = null;
            }
        }

        public bool IsPrivacyOptionsRequired()
        {
            try
            {
                return _EmpowerAds_IsPrivacyOptionsRequired();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} IsPrivacyOptionsRequired failed: {e.Message}");
                return false;
            }
        }

        public void ShowPrivacyOptionsForm(Action<bool> onComplete)
        {
            _privacyFormCallback = onComplete;

            try
            {
                _EmpowerAds_ShowPrivacyOptionsForm();
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ShowPrivacyOptionsForm failed: {e.Message}");
                _privacyFormCallback?.Invoke(false);
                _privacyFormCallback = null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Interstitial Ads
        // ------------------------------------------------------------------ //

        public void LoadInterstitialAd(string zoneId)
        {
            try
            {
                _EmpowerAds_LoadInterstitialAd(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} LoadInterstitialAd failed: {e.Message}");
            }
        }

        public void ShowInterstitial(string zoneId)
        {
            try
            {
                _EmpowerAds_ShowInterstitial(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ShowInterstitial failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Rewarded Ads
        // ------------------------------------------------------------------ //

        public void LoadRewardedAd(string zoneId)
        {
            try
            {
                _EmpowerAds_LoadRewardedAd(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} LoadRewardedAd failed: {e.Message}");
            }
        }

        public void ShowRewarded(string zoneId)
        {
            try
            {
                _EmpowerAds_ShowRewarded(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ShowRewarded failed: {e.Message}");
            }
        }

        public void ShowRewarded(string zoneId, string customData)
        {
            try
            {
                _EmpowerAds_ShowRewardedWithCustomData(zoneId, customData ?? "");
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ShowRewarded failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  App Open Ads
        // ------------------------------------------------------------------ //

        public void LoadAppOpenAd(string zoneId)
        {
            try
            {
                _EmpowerAds_LoadAppOpenAd(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} LoadAppOpenAd failed: {e.Message}");
            }
        }

        public void ShowAppOpen(string zoneId)
        {
            try
            {
                _EmpowerAds_ShowAppOpen(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ShowAppOpen failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Variant / Ext / Screen tracking (not bridged on iOS yet)
        // ------------------------------------------------------------------ //

        public void SetVariant(string variant, Action onApplied)
        {
            Debug.LogWarning($"{Tag} SetVariant is not available on iOS in this package version.");
            // Nothing is pending on iOS, so code that loads a zone in the callback still runs.
            onApplied?.Invoke();
        }

        public void SetExt(string ext, Action onApplied)
        {
            Debug.LogWarning($"{Tag} SetExt is not available on iOS in this package version.");
            // Nothing is pending on iOS, so code that loads a zone in the callback still runs.
            onApplied?.Invoke();
        }

        public void SetScreenInfo(string variant, string ext, Action onApplied)
        {
            Debug.LogWarning($"{Tag} SetScreenInfo is not available on iOS in this package version.");
            // Nothing is pending on iOS, so code that loads a zone in the callback still runs.
            onApplied?.Invoke();
        }

        public void TrackScreenView(string screenName)
        {
            Debug.LogWarning($"{Tag} TrackScreenView is not available on iOS in this package version.");
        }

        public void SetAdRevenueListener(Action<EmpowerAdRevenue> onAdRevenuePaid)
        {
            // Ad revenue events are not bridged on iOS yet; the event is never raised there.
        }

        // ------------------------------------------------------------------ //
        //  Banner Ads
        // ------------------------------------------------------------------ //

        public void LoadBannerAd(string zoneId, int width, int height, int position, string customParameters, int reportPosition)
        {
            // customParameters and reportPosition are not bridged on iOS yet.
            try
            {
                _EmpowerAds_LoadBannerAd(zoneId, width, height, position);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} LoadBannerAd failed: {e.Message}");
            }
        }

        public void PauseBannerZone(string zoneId)
        {
            try
            {
                _EmpowerAds_PauseBannerZone(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} PauseBannerZone failed: {e.Message}");
            }
        }

        public void ResumeBannerZone(string zoneId)
        {
            try
            {
                _EmpowerAds_ResumeBannerZone(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ResumeBannerZone failed: {e.Message}");
            }
        }

        public void DestroyBannerZone(string zoneId)
        {
            try
            {
                _EmpowerAds_DestroyBannerZone(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} DestroyBannerZone failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Preroll Ads
        // ------------------------------------------------------------------ //

        public void LoadPrerollAd(string zoneId, string contentUrl, bool muted)
        {
            try
            {
                _EmpowerAds_LoadPrerollAd(zoneId, contentUrl, muted);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} LoadPrerollAd failed: {e.Message}");
            }
        }

        public void PausePreroll(string zoneId)
        {
            try
            {
                _EmpowerAds_PausePreroll(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} PausePreroll failed: {e.Message}");
            }
        }

        public void ResumePreroll(string zoneId)
        {
            try
            {
                _EmpowerAds_ResumePreroll(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} ResumePreroll failed: {e.Message}");
            }
        }

        public void DestroyPreroll(string zoneId)
        {
            try
            {
                _EmpowerAds_DestroyPreroll(zoneId);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Tag} DestroyPreroll failed: {e.Message}");
            }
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

        // ------------------------------------------------------------------ //
        //  Native Message Routing
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Called by <see cref="EmpowerAdsCallbackReceiverIOS"/> when the native
        /// Objective-C bridge sends a <c>UnitySendMessage</c>. Parses the JSON
        /// payload and dispatches to the appropriate callback or event listener.
        /// </summary>
        /// <param name="methodName">
        /// The method name sent from native code (e.g. "OnSdkReady", "OnBannerStatusChanged").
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

        // The payloads from the native Objective-C bridge are simple flat JSON
        // objects. We use lightweight manual parsing to avoid allocating
        // JsonUtility wrapper classes for each distinct payload shape.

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

            // Find the closing quote, handling escaped quotes.
            int closeQuote = openQuote + 1;
            while (closeQuote < json.Length)
            {
                if (json[closeQuote] == '"' && json[closeQuote - 1] != '\\')
                    break;
                closeQuote++;
            }

            if (closeQuote >= json.Length)
                return "";

            return json.Substring(openQuote + 1, closeQuote - openQuote - 1);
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
    /// calls from the native Objective-C bridge. The GameObject is created
    /// automatically and marked <c>DontDestroyOnLoad</c> so it persists across
    /// scene loads.
    ///
    /// The native bridge sends messages to a GameObject named
    /// <c>"EmpowerAdsCallbackReceiver"</c>. Each message method receives a JSON
    /// string payload and forwards it to
    /// <see cref="EmpowerAdsPlatformIOS.HandleNativeMessage"/>.
    ///
    /// This class is separate from the Android callback receiver because each
    /// platform file is wrapped in its own preprocessor directive
    /// (<c>#if UNITY_IOS</c> / <c>#if UNITY_ANDROID</c>). Only one is compiled
    /// per target platform, so there is no conflict.
    /// </summary>
    internal class EmpowerAdsCallbackReceiverIOS : MonoBehaviour
    {
        private static EmpowerAdsCallbackReceiverIOS _instance;
        private static EmpowerAdsPlatformIOS _platform;

        /// <summary>
        /// Creates the singleton receiver GameObject if it does not already exist.
        /// </summary>
        /// <param name="platform">The iOS platform instance to route messages to.</param>
        internal static void CreateInstance(EmpowerAdsPlatformIOS platform)
        {
            _platform = platform;

            if (_instance != null)
                return;

            var go = new GameObject("EmpowerAdsCallbackReceiver");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            _instance = go.AddComponent<EmpowerAdsCallbackReceiverIOS>();
        }

        // ------------------------------------------------------------------ //
        //  UnitySendMessage targets
        //  Each method below corresponds to a method name passed from the
        //  native Objective-C bridge via UnitySendMessage.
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
    }
}
#endif
