using System;
using System.Collections.Generic;
using Empower.MobileAds;
using UnityEngine;

namespace Empower.MobileAds.Samples
{
    /// <summary>
    /// Self-contained Android ad test harness. Attach this to a single GameObject in an otherwise
    /// empty scene, build for Android, and drive every ad format from the on-screen buttons. All SDK
    /// callbacks are appended to a scrolling event log so behaviour is visible directly on-device — no
    /// Canvas, prefabs, or scene wiring required (rendered with <see cref="OnGUI"/>).
    ///
    /// The app identifier (<c>test_android</c>) and zone IDs below are Empower's live test
    /// placement. By default the "Mock" toggle is ON, which registers the bundled
    /// <c>mock_appview_response.json</c> (Google AdMob test ad units) so every format fills reliably
    /// regardless of backend demand. Turn Mock OFF before Initialize to hit the live backend instead.
    /// Replace the app identifier / zone IDs with your own account's for production testing.
    /// </summary>
    public class EmpowerAdTester : MonoBehaviour
    {
        // --- Configuration (Empower live "test_android" zones) ----------------------------------- //

        private const string AppAdIdentifier = "test_android";

        private const string BannerZone       = "159316";
        private const string InterstitialZone = "159318";
        private const string AppOpenZone      = "161465";
        private const string RewardedZone     = "159319";
        private const string PrerollZone      = "159320";

        // Content video the preroll is inserted in front of (same clip the native sample uses).
        private const string PrerollContentUrl =
            "https://avtshare01.rz.tu-ilmenau.de/avt-vqdb-uhd-1/test_1/segments/" +
            "bigbuck_bunny_8bit_15000kbps_1080p_60.0fps_h264.mp4";

        // --- State ------------------------------------------------------------------------------- //

        private readonly List<string> _log = new List<string>();
        private const int MaxLogLines = 200;

        private Vector2 _logScroll;
        private bool _initialized;
        private int _rewardCoins;

        // When true (and set before Initialize), the bundled mock_appview_response.json is registered
        // so every format fills with Google test ads regardless of what the live backend serves.
        private bool _useMock = true;

        // --- Lifecycle --------------------------------------------------------------------------- //

        private void Awake()
        {
            // The tester's button column is taller than a landscape screen and OnGUI content
            // does not scroll, so lock the harness to portrait.
            Screen.orientation = ScreenOrientation.Portrait;

            // Subscribe BEFORE Initialize so no early callback is missed.
            EmpowerAds.OnSdkReady                 += HandleSdkReady;
            EmpowerAds.OnSdkFailed                += HandleSdkFailed;
            EmpowerAds.OnBannerStatusChanged      += HandleBannerStatus;
            EmpowerAds.OnInterstitialStatusChanged += HandleInterstitialStatus;
            EmpowerAds.OnRewardedStatusChanged    += HandleRewardedStatus;
            EmpowerAds.OnAppOpenStatusChanged     += HandleAppOpenStatus;
            EmpowerAds.OnPrerollStatusChanged     += HandlePrerollStatus;
            EmpowerAds.OnPrerollEvent             += HandlePrerollEvent;
            EmpowerAds.OnAdRevenuePaid            += HandleAdRevenue;

            Log("Tester ready. Tap 'Initialize SDK' to begin.");
        }

        private void OnDestroy()
        {
            EmpowerAds.OnSdkReady                 -= HandleSdkReady;
            EmpowerAds.OnSdkFailed                -= HandleSdkFailed;
            EmpowerAds.OnBannerStatusChanged      -= HandleBannerStatus;
            EmpowerAds.OnInterstitialStatusChanged -= HandleInterstitialStatus;
            EmpowerAds.OnRewardedStatusChanged    -= HandleRewardedStatus;
            EmpowerAds.OnAppOpenStatusChanged     -= HandleAppOpenStatus;
            EmpowerAds.OnPrerollStatusChanged     -= HandlePrerollStatus;
            EmpowerAds.OnPrerollEvent             -= HandlePrerollEvent;
            EmpowerAds.OnAdRevenuePaid            -= HandleAdRevenue;
        }

        // --- SDK callbacks ----------------------------------------------------------------------- //

        private void HandleSdkReady()
        {
            _initialized = true;
            Log("✅ SDK ready");
        }

        private void HandleAdRevenue(EmpowerAdRevenue revenue) =>
            Log($"[revenue {revenue.ZoneId}] {revenue.AdFormat} {revenue.Value:0.000000} {revenue.CurrencyCode} via {revenue.Provider}");

        private void HandleSdkFailed(string error)
        {
            _initialized = false;
            Log($"❌ SDK failed: {error}");
        }

        private void HandleBannerStatus(AdStatus status, string zoneId) =>
            Log($"[banner {zoneId}] {status}");

        private void HandleInterstitialStatus(AdStatus status, string zoneId) =>
            Log($"[interstitial {zoneId}] {status}");

        private void HandleRewardedStatus(AdStatus status, string zoneId)
        {
            Log($"[rewarded {zoneId}] {status}");

            // Grant the reward ONLY on the dedicated Rewarded status — never on Closed/Skipped.
            if (status == AdStatus.Rewarded)
            {
                _rewardCoins += 10;
                Log($"🪙 Reward granted! Coins = {_rewardCoins}");
            }
        }

        private void HandleAppOpenStatus(AdStatus status, string zoneId) =>
            Log($"[appOpen {zoneId}] {status}");

        private void HandlePrerollStatus(AdStatus status, string zoneId) =>
            Log($"[preroll {zoneId}] {status}");

        private void HandlePrerollEvent(string eventName, string zoneId, string error) =>
            Log(string.IsNullOrEmpty(error)
                ? $"[preroll {zoneId}] event: {eventName}"
                : $"[preroll {zoneId}] event: {eventName} (error: {error})");

        // --- GUI --------------------------------------------------------------------------------- //

        private void OnGUI()
        {
            // Scale the UI up so buttons are tappable on high-DPI devices.
            float scale = Mathf.Max(1f, Screen.width / 640f);
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), Vector2.zero);

            GUILayout.BeginArea(new Rect(12, 12, 616, (Screen.height / scale) - 24));

            GUILayout.Label($"<b>Empower Ad Tester</b>  —  SDK: {(_initialized ? "ready" : "not initialized")}   Coins: {_rewardCoins}");

            Section("SDK");
            Row(
                ("Initialize SDK", Initialize),
                ($"Mock: {(_useMock ? "ON" : "OFF")}", ToggleMock));
            Row(
                ("Is Initialized?", () => Log($"IsSdkInitialized = {EmpowerAds.IsSdkInitialized()}")),
                ("Shutdown", () => { EmpowerAds.Shutdown(); _initialized = false; Log("Shutdown requested"); }));
            Row(
                ("Request Consent", () => EmpowerAds.RequestConsent(ok => Log($"Consent complete: {ok}"))),
                ("Privacy Required?", () => Log($"IsPrivacyOptionsRequired = {EmpowerAds.IsPrivacyOptionsRequired()}")),
                ("Privacy Form", () => EmpowerAds.ShowPrivacyOptionsForm(ok => Log($"Privacy form complete: {ok}"))));

            Section("Variant / Screen");
            Row(
                ("Set Variant", () => EmpowerAds.SetVariant("@unity-test", () => Log("Variant applied"))),
                ("Set Ext", () => EmpowerAds.SetExt("level=3", () => Log("Ext applied"))),
                ("Screen View", () => { EmpowerAds.TrackScreenView("ad_tester"); Log("Screen view sent"); }));

            Section($"Banner ({BannerZone})");
            Row(
                ("Load Top", () => EmpowerAds.LoadBannerAd(BannerZone, BannerPosition.TopCenter)),
                ("Load Bottom", () => EmpowerAds.LoadBannerAd(BannerZone, BannerPosition.BottomCenter)),
                ("Load + Params", () => EmpowerAds.LoadBannerAd(BannerZone, BannerPosition.BottomCenter, 320, 50,
                    "category=sports&section=news", BannerReportPosition.TopRightFloating)));
            Row(
                ("Pause", () => EmpowerAds.PauseBannerZone(BannerZone)),
                ("Resume", () => EmpowerAds.ResumeBannerZone(BannerZone)),
                ("Destroy", () => EmpowerAds.DestroyBannerZone(BannerZone)));

            // Preroll comes before the fullscreen formats so its controls stay above (and thus
            // reachable during) the centered 16:9 native video overlay.
            Section($"Preroll ({PrerollZone})");
            Row(
                ("Load", () => EmpowerAds.LoadPrerollAd(PrerollZone, PrerollContentUrl)),
                ("Pause", () => EmpowerAds.PausePreroll(PrerollZone)),
                ("Resume", () => EmpowerAds.ResumePreroll(PrerollZone)),
                ("Destroy", () => EmpowerAds.DestroyPreroll(PrerollZone)));

            Section($"Interstitial ({InterstitialZone})");
            Row(
                ("Load", () => EmpowerAds.LoadInterstitialAd(InterstitialZone)),
                ("Show", () => EmpowerAds.ShowInterstitial(InterstitialZone)));

            Section($"Rewarded ({RewardedZone})");
            Row(
                ("Load", () => EmpowerAds.LoadRewardedAd(RewardedZone)),
                ("Show", () => EmpowerAds.ShowRewarded(RewardedZone)));

            Section($"App Open ({AppOpenZone})");
            Row(
                ("Load", () => EmpowerAds.LoadAppOpenAd(AppOpenZone)),
                ("Show", () => EmpowerAds.ShowAppOpen(AppOpenZone)));

            DrawLog();

            GUILayout.EndArea();
        }

        private void ToggleMock()
        {
            if (_initialized)
            {
                Log("Mock can only be changed before Initialize.");
                return;
            }
            _useMock = !_useMock;
            Log($"Mock responses {(_useMock ? "ON" : "OFF")} (applied at Initialize).");
        }

        private void Initialize()
        {
            var config = new EmpowerAdsConfig(AppAdIdentifier, AppAdIdentifier)
            {
                DebugMode = true,
                LogLevel  = EmpowerLogLevel.All,
            };

            if (_useMock)
            {
                var mock = Resources.Load<TextAsset>("mock_appview_response");
                if (mock != null)
                {
                    config.MockAppViewJson = mock.text;
                    Log("Mock appview ENABLED — serving bundled Google test ads.");
                }
                else
                {
                    Log("⚠️ Mock ON but 'mock_appview_response' not found in a Resources folder.");
                }
            }

            Log("Initializing SDK…");
            EmpowerAds.Initialize(config, ok => Log($"Initialize callback: {ok}"));
        }

        // --- Tiny immediate-mode helpers --------------------------------------------------------- //

        private static void Section(string title)
        {
            GUILayout.Space(6);
            GUILayout.Label($"<b>{title}</b>");
        }

        private static void Row(params (string label, Action action)[] buttons)
        {
            GUILayout.BeginHorizontal();
            foreach (var (label, action) in buttons)
            {
                if (GUILayout.Button(label, GUILayout.Height(44)))
                {
                    action();
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawLog()
        {
            GUILayout.Space(6);
            GUILayout.Label("<b>Event log</b>");
            _logScroll = GUILayout.BeginScrollView(_logScroll, GUILayout.Height(220));
            // Newest first.
            for (int i = _log.Count - 1; i >= 0; i--)
            {
                GUILayout.Label(_log[i]);
            }
            GUILayout.EndScrollView();
        }

        private void Log(string message)
        {
            string line = $"{Time.realtimeSinceStartup,7:0.0}s  {message}";
            _log.Add(line);
            if (_log.Count > MaxLogLines)
            {
                _log.RemoveRange(0, _log.Count - MaxLogLines);
            }
            Debug.Log($"[EmpowerAdTester] {message}");
        }
    }
}
