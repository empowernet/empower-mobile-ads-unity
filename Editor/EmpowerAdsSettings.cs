using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Empower.MobileAds.Editor
{
    /// <summary>
    /// Project-level settings for the iOS build, edited in Project Settings > Empower Mobile Ads.
    /// Kept under Assets/ so that updating the package doesn't reset them.
    /// </summary>
    public class EmpowerAdsSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/EmpowerMobileAds/EmpowerAdsSettings.asset";

        /// <summary>Google's sample AdMob app ID. It only serves test ads.</summary>
        public const string TestAdMobAppId = "ca-app-pub-3940256099942544~1458002511";

        [SerializeField]
        [Tooltip("Your app's AdMob app ID for iOS (ca-app-pub-…~…), written to Info.plist as GADApplicationIdentifier.")]
        private string iosAdMobAppId = "";

        public string IosAdMobAppId => (iosAdMobAppId ?? "").Trim();

        private static readonly Regex AppIdPattern = new Regex(@"^ca-app-pub-\d{16}~\d{10}$");

        public static bool IsValidAppId(string id) => !string.IsNullOrEmpty(id) && AppIdPattern.IsMatch(id.Trim());

        /// <summary>The settings, or null when the project has none yet.</summary>
        public static EmpowerAdsSettings Load() => AssetDatabase.LoadAssetAtPath<EmpowerAdsSettings>(AssetPath);

        /// <summary>The settings, created under Assets/ when missing (also for build scripts that set the ID).</summary>
        public static EmpowerAdsSettings LoadOrCreate()
        {
            var settings = Load();
            if (settings != null) return settings;
            settings = CreateInstance<EmpowerAdsSettings>();
            if (!AssetDatabase.IsValidFolder("Assets/EmpowerMobileAds"))
                AssetDatabase.CreateFolder("Assets", "EmpowerMobileAds");
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }

    internal static class EmpowerAdsSettingsProvider
    {
        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider("Project/Empower Mobile Ads", SettingsScope.Project)
            {
                label = "Empower Mobile Ads",
                keywords = new[] { "Empower", "AdMob", "GADApplicationIdentifier", "iOS" },
                guiHandler = _ =>
                {
                    var settings = new SerializedObject(EmpowerAdsSettings.LoadOrCreate());
                    var appId = settings.FindProperty("iosAdMobAppId");
                    EditorGUILayout.LabelField("iOS", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(appId, new GUIContent("AdMob App ID"));
                    string value = (appId.stringValue ?? "").Trim();
                    if (string.IsNullOrEmpty(value))
                        EditorGUILayout.HelpBox(
                            "Without your AdMob app ID the build keeps the one already in Info.plist, or uses Google's " +
                            "test ID, which serves no real AdMob or Google ads (also none through AppLovin MAX).",
                            MessageType.Warning);
                    else if (!EmpowerAdsSettings.IsValidAppId(value))
                        EditorGUILayout.HelpBox("Expected ca-app-pub-XXXXXXXXXXXXXXXX~XXXXXXXXXX (the app ID, with ~, not an ad unit ID with /).",
                            MessageType.Error);
                    settings.ApplyModifiedProperties();
                },
            };
        }
    }
}
