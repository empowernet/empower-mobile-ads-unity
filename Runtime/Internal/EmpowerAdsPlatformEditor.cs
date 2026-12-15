#if UNITY_EDITOR
using System;
using UnityEngine;

namespace Empower.MobileAds.Internal
{
    internal class EmpowerAdsPlatformEditor : IEmpowerAdsPlatform
    {
        private const string Tag = "[EmpowerAds-Editor]";

        // SDK Lifecycle

        public void Initialize(EmpowerAdsConfig config, Action<bool> onComplete)
        {
            Debug.Log($"{Tag} Initialize called with config: {config}");
            onComplete?.Invoke(true);
        }

        public bool IsSdkInitialized()
        {
            Debug.Log($"{Tag} IsSdkInitialized called");
            return true;
        }

        public void Shutdown()
        {
            Debug.Log($"{Tag} Shutdown called");
        }

        // Settings

        public void SetAdsDisabled(bool disabled)
        {
            Debug.Log($"{Tag} SetAdsDisabled({disabled})");
        }

        public void SetDebugMode(bool enabled)
        {
            Debug.Log($"{Tag} SetDebugMode({enabled})");
        }

        public void SetLogLevel(EmpowerLogLevel level)
        {
            Debug.Log($"{Tag} SetLogLevel({level})");
        }

        // Privacy / Consent

        public void RequestConsent(Action<bool> onComplete)
        {
            Debug.Log($"{Tag} RequestConsent called");
            onComplete?.Invoke(true);
        }

        public bool IsPrivacyOptionsRequired()
        {
            Debug.Log($"{Tag} IsPrivacyOptionsRequired called");
            return false;
        }

        public void ShowPrivacyOptionsForm(Action<bool> onComplete)
        {
            Debug.Log($"{Tag} ShowPrivacyOptionsForm called");
            onComplete?.Invoke(true);
        }

        // Interstitial

        public void LoadInterstitialAd(string zoneId)
        {
            Debug.Log($"{Tag} LoadInterstitialAd({zoneId})");
        }

        public void ShowInterstitial(string zoneId)
        {
            Debug.Log($"{Tag} ShowInterstitial({zoneId})");
        }

        // Rewarded

        public void LoadRewardedAd(string zoneId)
        {
            Debug.Log($"{Tag} LoadRewardedAd({zoneId})");
        }

        public void ShowRewarded(string zoneId)
        {
            Debug.Log($"{Tag} ShowRewarded({zoneId})");
        }

        public void ShowRewarded(string zoneId, string customData)
        {
            Debug.Log($"{Tag} ShowRewarded({zoneId}, {customData})");
        }

        // App Open

        public void LoadAppOpenAd(string zoneId)
        {
            Debug.Log($"{Tag} LoadAppOpenAd({zoneId})");
        }

        public void ShowAppOpen(string zoneId)
        {
            Debug.Log($"{Tag} ShowAppOpen({zoneId})");
        }

        // Variant / Ext / Screen tracking

        public void SetVariant(string variant, Action onApplied)
        {
            Debug.Log($"{Tag} SetVariant({variant})");
            onApplied?.Invoke();
        }

        public void SetExt(string ext, Action onApplied)
        {
            Debug.Log($"{Tag} SetExt({ext})");
            onApplied?.Invoke();
        }

        public void SetScreenInfo(string variant, string ext, Action onApplied)
        {
            Debug.Log($"{Tag} SetScreenInfo({variant}, {ext})");
            onApplied?.Invoke();
        }

        public void TrackScreenView(string screenName)
        {
            Debug.Log($"{Tag} TrackScreenView({screenName})");
        }

        public void SetAdRevenueListener(Action<EmpowerAdRevenue> onAdRevenuePaid)
        {
            // The editor stub serves no ads, so it reports no revenue.
        }

        // Banner

        public void LoadBannerAd(string zoneId, int width, int height, int position, string customParameters, int reportPosition)
        {
            string[] names = { "TopLeft","TopCenter","TopRight","CenterLeft","Centered","CenterRight","BottomLeft","BottomCenter","BottomRight" };
            string pos = position >= 0 && position < names.Length ? names[position] : position.ToString();
            Debug.Log($"{Tag} LoadBannerAd({zoneId}, {width}x{height}, {pos})");
        }

        public void PauseBannerZone(string zoneId)
        {
            Debug.Log($"{Tag} PauseBannerZone({zoneId})");
        }

        public void ResumeBannerZone(string zoneId)
        {
            Debug.Log($"{Tag} ResumeBannerZone({zoneId})");
        }

        public void DestroyBannerZone(string zoneId)
        {
            Debug.Log($"{Tag} DestroyBannerZone({zoneId})");
        }

        // Preroll

        public void LoadPrerollAd(string zoneId, string contentUrl, bool muted)
        {
            Debug.Log($"{Tag} LoadPrerollAd({zoneId}, contentUrl={contentUrl}, muted={muted})");
        }

        public void PausePreroll(string zoneId)
        {
            Debug.Log($"{Tag} PausePreroll({zoneId})");
        }

        public void ResumePreroll(string zoneId)
        {
            Debug.Log($"{Tag} ResumePreroll({zoneId})");
        }

        public void DestroyPreroll(string zoneId)
        {
            Debug.Log($"{Tag} DestroyPreroll({zoneId})");
        }

        // Event registration

        public void SetSdkReadyListener(Action onReady, Action<string> onFailed)
        {
            Debug.Log($"{Tag} SetSdkReadyListener registered");
            onReady?.Invoke();
        }

        public void SetBannerStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            Debug.Log($"{Tag} SetBannerStatusListener registered");
        }

        public void SetInterstitialStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            Debug.Log($"{Tag} SetInterstitialStatusListener registered");
        }

        public void SetRewardedStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            Debug.Log($"{Tag} SetRewardedStatusListener registered");
        }

        public void SetAppOpenStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            Debug.Log($"{Tag} SetAppOpenStatusListener registered");
        }

        public void SetPrerollStatusListener(Action<AdStatus, string> onStatusChanged)
        {
            Debug.Log($"{Tag} SetPrerollStatusListener registered");
        }

        public void SetPrerollEventListener(Action<string, string, string> onEvent)
        {
            Debug.Log($"{Tag} SetPrerollEventListener registered");
        }
    }
}
#endif
