using System;

namespace Empower.MobileAds.Internal
{
    internal interface IEmpowerAdsPlatform
    {
        // SDK Lifecycle
        void Initialize(EmpowerAdsConfig config, Action<bool> onComplete);
        bool IsSdkInitialized();
        void Shutdown();

        // Settings
        void SetAdsDisabled(bool disabled);
        void SetDebugMode(bool enabled);
        void SetLogLevel(EmpowerLogLevel level);

        // Variant / Ext / Screen tracking
        void SetVariant(string variant, Action onApplied);
        void SetExt(string ext, Action onApplied);
        void SetScreenInfo(string variant, string ext, Action onApplied);
        void TrackScreenView(string screenName);

        // Privacy / Consent
        void RequestConsent(Action<bool> onComplete);
        bool IsPrivacyOptionsRequired();
        void ShowPrivacyOptionsForm(Action<bool> onComplete);

        // Interstitial
        void LoadInterstitialAd(string zoneId);
        void ShowInterstitial(string zoneId);

        // Rewarded
        void LoadRewardedAd(string zoneId);
        void ShowRewarded(string zoneId);
        void ShowRewarded(string zoneId, string customData);

        // App Open
        void LoadAppOpenAd(string zoneId);
        void ShowAppOpen(string zoneId);

        // Banner
        void LoadBannerAd(string zoneId, int width, int height, int position, string customParameters, int reportPosition);
        void PauseBannerZone(string zoneId);
        void ResumeBannerZone(string zoneId);
        void DestroyBannerZone(string zoneId);

        // Preroll
        void LoadPrerollAd(string zoneId, string contentUrl, bool muted);
        void PausePreroll(string zoneId);
        void ResumePreroll(string zoneId);
        void DestroyPreroll(string zoneId);

        // Event registration
        void SetSdkReadyListener(Action onReady, Action<string> onFailed);
        void SetBannerStatusListener(Action<AdStatus, string> onStatusChanged);
        void SetInterstitialStatusListener(Action<AdStatus, string> onStatusChanged);
        void SetRewardedStatusListener(Action<AdStatus, string> onStatusChanged);
        void SetAppOpenStatusListener(Action<AdStatus, string> onStatusChanged);
        void SetPrerollStatusListener(Action<AdStatus, string> onStatusChanged);
        void SetPrerollEventListener(Action<string, string, string> onEvent); // event, zoneId, error
        void SetAdRevenueListener(Action<EmpowerAdRevenue> onAdRevenuePaid);
    }
}
