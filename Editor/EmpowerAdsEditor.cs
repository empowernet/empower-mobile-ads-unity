#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using System.IO;
using System.Text.RegularExpressions;

namespace Empower.MobileAds.Editor
{
    /// <summary>
    /// Menu item for validating the Empower Mobile Ads project configuration.
    /// Accessible via Empower > Mobile Ads > Validate Setup in the Unity menu bar.
    /// </summary>
    public static class EmpowerAdsSetup
    {
        private const string Tag = "[Empower Mobile Ads]";
        internal const int RequiredAndroidMinApi = 24;
        private const string RequiredIosTarget = "13.0";

        [MenuItem("Empower/Mobile Ads/Validate Setup")]
        public static void ValidateSetup()
        {
            Debug.Log($"{Tag} Running project validation...");
            bool allPassed = true;

            // --- Check if EDM4U is present ---
            bool edmPresent = IsEdm4uPresent();
            if (edmPresent)
            {
                Debug.Log($"{Tag} [PASS] External Dependency Manager for Unity (EDM4U) detected.");
            }
            else
            {
                Debug.LogWarning(
                    $"{Tag} [WARN] External Dependency Manager for Unity (EDM4U) not found. " +
                    "Android dependencies will not be resolved automatically. " +
                    "iOS builds will use a fallback Podfile generator. " +
                    "Install EDM4U from https://github.com/googlesamples/unity-jar-resolver for the best experience.");
            }

            // --- Check Android min API level ---
#if UNITY_ANDROID
            int currentMinApi = (int)PlayerSettings.Android.minSdkVersion;
            if (currentMinApi >= RequiredAndroidMinApi)
            {
                Debug.Log($"{Tag} [PASS] Android minimum API level is {currentMinApi} (>= {RequiredAndroidMinApi}).");
            }
            else
            {
                Debug.LogError(
                    $"{Tag} [FAIL] Android minimum API level is {currentMinApi}, " +
                    $"but Empower Mobile Ads requires at least API {RequiredAndroidMinApi}. " +
                    "Go to Player Settings > Android > Minimum API Level to fix this.");
                allPassed = false;
            }

            // --- Check the Android build tools Unity ships ---
            // The native SDK needs Android Gradle Plugin 8.6 or newer and compileSdk 35.
            // Unity 6000.0.45f1, 6000.1 and newer ship both.
            if (IsAndroidToolchainSupported(Application.unityVersion))
            {
                Debug.Log($"{Tag} [PASS] Unity {Application.unityVersion} ships Android build tools the native SDK supports.");
            }
            else
            {
                Debug.LogError(
                    $"{Tag} [FAIL] Unity {Application.unityVersion} ships an Android Gradle Plugin older than 8.6. " +
                    "The Android build fails at checkAarMetadata. Use Unity 6000.0.45f1 or newer, or 6000.1 or newer.");
                allPassed = false;
            }
#endif

            // --- Check iOS deployment target ---
#if UNITY_IOS
            string iosTarget = PlayerSettings.iOS.targetOSVersionString;
            if (!string.IsNullOrEmpty(iosTarget) && CompareVersions(iosTarget, RequiredIosTarget) >= 0)
            {
                Debug.Log($"{Tag} [PASS] iOS deployment target is {iosTarget} (>= {RequiredIosTarget}).");
            }
            else
            {
                Debug.LogError(
                    $"{Tag} [FAIL] iOS deployment target is '{iosTarget}', " +
                    $"but Empower Mobile Ads requires at least {RequiredIosTarget}. " +
                    "Go to Player Settings > iOS > Target minimum iOS Version to fix this.");
                allPassed = false;
            }
#endif

            // --- Check that the dependency XML is present ---
            string xmlPath = FindDependencyXml();
            if (!string.IsNullOrEmpty(xmlPath))
            {
                Debug.Log($"{Tag} [PASS] Dependency XML found at: {xmlPath}");
            }
            else
            {
                Debug.LogError(
                    $"{Tag} [FAIL] EmpowerAdsDependencies.xml not found in the Editor folder. " +
                    "Re-import the Empower Mobile Ads package to restore it.");
                allPassed = false;
            }

            // --- Summary ---
            if (allPassed)
            {
                Debug.Log($"{Tag} Validation complete. All checks passed.");
                EditorUtility.DisplayDialog(
                    "Empower Mobile Ads",
                    "All validation checks passed. Your project is configured correctly.",
                    "OK");
            }
            else
            {
                Debug.LogWarning($"{Tag} Validation complete with issues. Check the Console for details.");
                EditorUtility.DisplayDialog(
                    "Empower Mobile Ads",
                    "Some validation checks failed. Please review the Console window for details and fix the issues listed.",
                    "OK");
            }
        }

        /// <summary>
        /// Checks whether External Dependency Manager for Unity (EDM4U) is available in the project.
        /// </summary>
        internal static bool IsEdm4uPresent()
        {
            // EDM4U exposes several well-known types. Check for the most common ones.
            return System.Type.GetType("Google.VersionHandler, Google.VersionHandler") != null
                || System.Type.GetType("GooglePlayServices.PlayServicesResolver, Google.JarResolver") != null
                || System.Type.GetType("Google.IOSResolver, Google.IOSResolver") != null;
        }

        /// <summary>
        /// True when this Unity version ships Android Gradle Plugin 8.6 or newer by default:
        /// 6000.0.45f1 and later 6000.0 patches (8.7.2), and every release from 6000.1 on. An
        /// unreadable version string counts as supported so the check never blocks a build.
        /// </summary>
        internal static bool IsAndroidToolchainSupported(string unityVersion)
        {
            var match = Regex.Match(unityVersion ?? "", @"^(\d+)\.(\d+)\.(\d+)");
            if (!match.Success) return true;

            int major = int.Parse(match.Groups[1].Value);
            int minor = int.Parse(match.Groups[2].Value);
            int patch = int.Parse(match.Groups[3].Value);

            if (major < 6000) return false;
            if (major > 6000) return true;
            if (minor == 0) return patch >= 45;
            return true;
        }

        /// <summary>
        /// Locates the EmpowerAdsDependencies.xml file relative to this script.
        /// </summary>
        private static string FindDependencyXml()
        {
            string[] guids = AssetDatabase.FindAssets("EmpowerAdsDependencies");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("EmpowerAdsDependencies.xml"))
                {
                    return path;
                }
            }
            return null;
        }

        /// <summary>
        /// Compares two version strings (e.g. "13.0" vs "12.4").
        /// Returns positive if a > b, zero if equal, negative if a < b.
        /// </summary>
        private static int CompareVersions(string a, string b)
        {
            string[] partsA = a.Split('.');
            string[] partsB = b.Split('.');
            int length = Mathf.Max(partsA.Length, partsB.Length);
            for (int i = 0; i < length; i++)
            {
                int numA = (i < partsA.Length && int.TryParse(partsA[i], out int va)) ? va : 0;
                int numB = (i < partsB.Length && int.TryParse(partsB[i], out int vb)) ? vb : 0;
                if (numA != numB)
                    return numA - numB;
            }
            return 0;
        }
    }

    /// <summary>
    /// Post-processes iOS builds to ensure the Xcode project is correctly configured
    /// for Empower Mobile Ads, regardless of whether EDM4U is present.
    /// </summary>
    public class EmpowerAdsPostProcessor : IPostprocessBuildWithReport
    {
        private const string Tag = "[Empower Mobile Ads]";
        // The native SDK's minimum. Never lower the game's own target: Unity 6 requires iOS 15 and
        // its Xcode project does not build when this forced every target down to 13.0.
        private const string MinimumDeploymentTarget = "13.0";
        private static string DeploymentTarget
        {
            get
            {
                string game = PlayerSettings.iOS.targetOSVersionString;
                if (System.Version.TryParse(game, out var g) && System.Version.TryParse(MinimumDeploymentTarget, out var m))
                    return g >= m ? game : MinimumDeploymentTarget;
                return MinimumDeploymentTarget;
            }
        }
        // Keep in step with Editor/EmpowerAdsDependencies.xml (EDM4U reads that one; this is the
        // Podfile written when EDM4U is not installed).
        private const string NativeSdkVersion = "~> 9.9.10";

        /// <summary>
        /// Purpose string shown in the iOS App Tracking Transparency (ATT) prompt.
        /// Required in Info.plist before the SDK can request IDFA authorization on
        /// iOS 14.5+. Without this key the app crashes when ATT is requested.
        /// Change the wording to match your app's tone if desired.
        /// </summary>
        private const string UserTrackingUsageDescription =
            "Your data will be used to deliver personalized ads and measure ad performance.";

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
                return;

#if UNITY_IOS
            string buildPath = report.summary.outputPath;
            Debug.Log($"{Tag} Post-processing iOS build at: {buildPath}");

            ModifyXcodeProject(buildPath);
            ModifyInfoPlist(buildPath);
            EnsurePodfile(buildPath);
            RunPodInstall(buildPath);

            Debug.Log($"{Tag} iOS post-processing complete.");
#endif
        }

#if UNITY_IOS
        /// <summary>
        /// Modifies the Xcode project (pbxproj) with required build settings.
        /// </summary>
        private static void ModifyXcodeProject(string buildPath)
        {
            string pbxprojPath = PBXProject.GetPBXProjectPath(buildPath);
            if (!File.Exists(pbxprojPath))
            {
                Debug.LogError($"{Tag} Could not find Xcode project at: {pbxprojPath}");
                return;
            }

            PBXProject project = new PBXProject();
            project.ReadFromFile(pbxprojPath);

            // Apply settings to both the main target and the UnityFramework target.
            string mainTargetGuid = project.GetUnityMainTargetGuid();
            string frameworkTargetGuid = project.GetUnityFrameworkTargetGuid();

            string[] targets = new[] { mainTargetGuid, frameworkTargetGuid };
            foreach (string targetGuid in targets)
            {
                if (string.IsNullOrEmpty(targetGuid))
                    continue;

                // 1. Set iOS deployment target
                project.SetBuildProperty(targetGuid, "IPHONEOS_DEPLOYMENT_TARGET", DeploymentTarget);
                Debug.Log($"{Tag} Set IPHONEOS_DEPLOYMENT_TARGET = {DeploymentTarget}");

                // 2. Enable Clang modules for @import support
                project.SetBuildProperty(targetGuid, "CLANG_ENABLE_MODULES", "YES");
                Debug.Log($"{Tag} Set CLANG_ENABLE_MODULES = YES");

                // 3. Add -ObjC to linker flags (required for category methods in static libraries)
                project.AddBuildProperty(targetGuid, "OTHER_LDFLAGS", "-ObjC");
                Debug.Log($"{Tag} Added -ObjC to OTHER_LDFLAGS");
            }

            // 4. Add framework search path to the UnityFramework target
            if (!string.IsNullOrEmpty(frameworkTargetGuid))
            {
                project.AddBuildProperty(frameworkTargetGuid, "FRAMEWORK_SEARCH_PATHS", "$(inherited)");
                project.AddBuildProperty(frameworkTargetGuid, "FRAMEWORK_SEARCH_PATHS", "$(PROJECT_DIR)/Frameworks");
                Debug.Log($"{Tag} Added framework search paths to UnityFramework target.");
            }

            project.WriteToFile(pbxprojPath);
            Debug.Log($"{Tag} Xcode project updated successfully.");
        }

        /// <summary>
        /// GADApplicationIdentifier, which the Google Mobile Ads SDK needs or it stops the app at launch.
        /// The ID from Project Settings > Empower Mobile Ads wins; without one, an ID the game already has
        /// (from Google's Unity plugin, or its own Info.plist) is kept; only when there is none does Google's
        /// test ID go in, with a warning. The package used to write the test ID over everything, so a game
        /// got no real AdMob or Google ads (none through AppLovin MAX either, video natives included)
        /// unless it edited the package.
        /// </summary>
        private static void SetAdMobAppId(PlistElementDict root)
        {
            string configured = EmpowerAdsSettings.Load()?.IosAdMobAppId ?? "";
            string existing = root["GADApplicationIdentifier"]?.AsString() ?? "";

            if (EmpowerAdsSettings.IsValidAppId(configured))
            {
                root.SetString("GADApplicationIdentifier", configured);
                Debug.Log($"{Tag} Set GADApplicationIdentifier = {configured} (Project Settings).");
                return;
            }
            if (!string.IsNullOrEmpty(configured))
                Debug.LogError($"{Tag} The AdMob app ID in Project Settings > Empower Mobile Ads is not valid: '{configured}'. " +
                               "Expected ca-app-pub-XXXXXXXXXXXXXXXX~XXXXXXXXXX.");
            if (!string.IsNullOrEmpty(existing) && existing != EmpowerAdsSettings.TestAdMobAppId)
            {
                Debug.Log($"{Tag} Keeping the game's GADApplicationIdentifier = {existing}.");
                return;
            }
            root.SetString("GADApplicationIdentifier", EmpowerAdsSettings.TestAdMobAppId);
            Debug.LogWarning($"{Tag} No AdMob app ID set: using Google's test ID, which serves no real AdMob or Google ads " +
                             "(none through AppLovin MAX either). Set yours in Project Settings > Empower Mobile Ads.");
        }

        /// <summary>
        /// Adds GADApplicationIdentifier and other required keys to Info.plist.
        /// </summary>
        private static void ModifyInfoPlist(string buildPath)
        {
            string plistPath = Path.Combine(buildPath, "Info.plist");
            if (!File.Exists(plistPath))
            {
                Debug.LogWarning($"{Tag} Info.plist not found at: {plistPath}");
                return;
            }

            PlistDocument plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            PlistElementDict root = plist.root;

            SetAdMobAppId(root);

            // NSUserTrackingUsageDescription — shown in the ATT prompt before the SDK
            // requests IDFA authorization on iOS 14.5+. Required or the app crashes
            // when tracking authorization is requested.
            if (!string.IsNullOrEmpty(UserTrackingUsageDescription) &&
                root["NSUserTrackingUsageDescription"] == null)
            {
                root.SetString("NSUserTrackingUsageDescription", UserTrackingUsageDescription);
                Debug.Log($"{Tag} Set NSUserTrackingUsageDescription.");
            }

            // SKAdNetworkItems — required for ad attribution on iOS 14+
            // (Only add if not already present; EDM4U or other tools may manage this.)
            if (root["SKAdNetworkItems"] == null)
            {
                PlistElementArray skArray = root.CreateArray("SKAdNetworkItems");
                // Google
                AddSKAdNetwork(skArray, "cstr6suwn9.skadnetwork");
                // AppLovin
                AddSKAdNetwork(skArray, "ludvb6z3bs.skadnetwork");
                Debug.Log($"{Tag} Added SKAdNetworkItems to Info.plist.");
            }

            plist.WriteToFile(plistPath);
            Debug.Log($"{Tag} Info.plist updated successfully.");
        }

        private static void AddSKAdNetwork(PlistElementArray array, string identifier)
        {
            PlistElementDict dict = array.AddDict();
            dict.SetString("SKAdNetworkIdentifier", identifier);
        }

        /// <summary>
        /// Runs 'pod install' automatically in the Xcode build directory.
        /// </summary>
        private static void RunPodInstall(string buildPath)
        {
            string podfilePath = Path.Combine(buildPath, "Podfile");
            if (!File.Exists(podfilePath))
            {
                Debug.Log($"{Tag} No Podfile found, skipping pod install.");
                return;
            }

            Debug.Log($"{Tag} Running 'pod install' in: {buildPath}");

            try
            {
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = "/bin/bash";
                process.StartInfo.Arguments = $"-l -c \"cd '{buildPath}' && pod install --repo-update\"";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();

                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();

                process.WaitForExit(120000); // 2 minute timeout

                if (process.ExitCode == 0)
                {
                    Debug.Log($"{Tag} pod install completed successfully.");
                    if (!string.IsNullOrEmpty(stdout))
                        Debug.Log($"{Tag} pod install output:\n{stdout}");
                }
                else
                {
                    Debug.LogWarning(
                        $"{Tag} pod install exited with code {process.ExitCode}. " +
                        $"You may need to run it manually.\n" +
                        $"stdout: {stdout}\nstderr: {stderr}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(
                    $"{Tag} Failed to run pod install automatically: {e.Message}. " +
                    "Please run 'pod install' manually in the Xcode build directory.");
            }
        }

        /// <summary>
        /// Creates or updates a Podfile in the Xcode build output if EDM4U is not handling
        /// CocoaPods integration. If EDM4U is present, it manages the Podfile on its own
        /// and this method does nothing.
        /// </summary>
        private static void EnsurePodfile(string buildPath)
        {
            if (EmpowerAdsSetup.IsEdm4uPresent())
            {
                Debug.Log($"{Tag} EDM4U detected. Skipping Podfile generation (EDM4U manages CocoaPods).");
                return;
            }

            string podfilePath = Path.Combine(buildPath, "Podfile");
            bool podfileExists = File.Exists(podfilePath);

            if (podfileExists)
            {
                // Check if our pod is already declared
                string existingContent = File.ReadAllText(podfilePath);
                if (existingContent.Contains("EmpowerMobileAds"))
                {
                    Debug.Log($"{Tag} Podfile already contains EmpowerMobileAds. No changes needed.");
                    return;
                }

                // Append our pod to the existing Podfile before the last 'end' statement
                Debug.Log($"{Tag} Appending EmpowerMobileAds pod to existing Podfile.");
                int lastEndIndex = existingContent.LastIndexOf("end");
                if (lastEndIndex >= 0)
                {
                    string before = existingContent.Substring(0, lastEndIndex);
                    string after = existingContent.Substring(lastEndIndex);
                    string insertion = $"  pod 'EmpowerMobileAds', '{NativeSdkVersion}'\n";
                    File.WriteAllText(podfilePath, before + insertion + after);
                }
                else
                {
                    Debug.LogWarning(
                        $"{Tag} Could not find 'end' in existing Podfile. " +
                        $"Please add \"pod 'EmpowerMobileAds', '{NativeSdkVersion}'\" manually.");
                }
            }
            else
            {
                // Generate a new Podfile from scratch
                Debug.Log($"{Tag} No Podfile found. Generating Podfile with EmpowerMobileAds pod.");
                string mainTarget = "Unity-iPhone";
                string podfileContent =
$@"source 'https://github.com/empowernet/specs.git'
source 'https://cdn.cocoapods.org/'
platform :ios, '{DeploymentTarget}'

target '{mainTarget}' do
end

target 'UnityFramework' do
  pod 'EmpowerMobileAds', '{NativeSdkVersion}'
end

post_install do |installer|
  installer.pods_project.targets.each do |target|
    target.build_configurations.each do |config|
      config.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '{DeploymentTarget}'
    end
  end
end
";
                File.WriteAllText(podfilePath, podfileContent);
                Debug.Log($"{Tag} Podfile created at: {podfilePath}");
                Debug.Log(
                    $"{Tag} IMPORTANT: Run 'pod install' in the Xcode build directory before opening the project, " +
                    "or install EDM4U to automate this step.");
            }
        }
#endif
    }

#if UNITY_ANDROID
    /// <summary>
    /// Post-processes the generated Gradle project to inject Empower Mobile Ads
    /// Maven dependencies automatically — the Android equivalent of the iOS Podfile generation.
    /// </summary>
    public class EmpowerAdsGradlePostProcessor : IPostGenerateGradleAndroidProject
    {
        private const string Tag = "[Empower Mobile Ads]";
        // Keep in step with Editor/EmpowerAdsDependencies.xml (EDM4U reads that one; these are
        // the lines written into the Gradle project when EDM4U is not installed).
        private const string EmpowerSdkVersion = "5.12.3";
        private const string DesugarJdkLibsVersion = "2.1.5";
        private const string BridgeKeepRule = "-keep class net.empower.mobile.ads.unity.** { *; }";

        // Maven repositories required to resolve the SDK, its mediation bundle and their
        // transitive ad dependencies. Each network below publishes only on its own Maven.
        private static readonly string[] MavenRepos =
        {
            "https://maven.empower.net/release",
            "https://artifacts.applovin.com/android",                                          // AppLovin
            "https://artifact.bytedance.com/repository/pangle/",                               // Pangle
            "https://android-sdk.is.com/",                                                     // DT Exchange
            "https://maven.ogury.co",                                                          // Ogury
            "https://dl-maven-android.mintegral.com/repository/mbridge_android_sdk_oversea",   // Mintegral
        };

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string rootPath = Path.GetDirectoryName(path);

            // Stop here with a message that names the fix. Without this the build fails later
            // inside Gradle (checkAarMetadata, manifest merger) with an error that does not.
            if (!EmpowerAdsSetup.IsAndroidToolchainSupported(Application.unityVersion))
            {
                throw new BuildFailedException(
                    $"{Tag} Unity {Application.unityVersion} ships an Android Gradle Plugin older than 8.6. " +
                    "Native SDK " + EmpowerSdkVersion + " needs 8.6 or newer and compileSdk 35. " +
                    "Use Unity 6000.0.45f1 or newer, or 6000.1 or newer.");
            }
            if ((int)PlayerSettings.Android.minSdkVersion < EmpowerAdsSetup.RequiredAndroidMinApi)
            {
                throw new BuildFailedException(
                    $"{Tag} Minimum API Level is {(int)PlayerSettings.Android.minSdkVersion}, but Empower Mobile Ads " +
                    $"requires {EmpowerAdsSetup.RequiredAndroidMinApi}. Set it under Player Settings > Android > Minimum API Level.");
            }

            EnsureGradleProperties(rootPath);
            EnsureKeepRules(path);
            EnableHardwareAcceleration(path);

            if (EmpowerAdsSetup.IsEdm4uPresent())
            {
                Debug.Log($"{Tag} EDM4U detected. Skipping dependency injection (EDM4U manages Android dependencies).");

                // EDM4U adds the dependencies but not the build options they need. The native SDK
                // requires core library desugaring in every module that depends on it, and the
                // build fails at checkAarMetadata without it.
                EnableCoreLibraryDesugaring(path);
                EnableCoreLibraryDesugaring(Path.Combine(rootPath, "launcher"));

                // EDM4U writes repositories into whichever Gradle template is enabled. Unity 6
                // reads them from settings.gradle only, so add any that are missing there.
                InjectMavenRepository(rootPath);
                Debug.Log($"{Tag} Android Gradle post-processing complete (EDM4U mode).");
                return;
            }

            Debug.Log($"{Tag} Injecting Android dependencies into Gradle project at: {path}");

            InjectMavenRepository(rootPath);
            InjectDependencies(path);

            // The SDK requires Java 8+ core library desugaring. InjectDependencies enables it on
            // unityLibrary; AGP also requires the consuming application module (:launcher) to enable
            // it, otherwise checkAarMetadata fails. (On older Unity the launcher is the app module.)
            EnableCoreLibraryDesugaring(Path.Combine(rootPath, "launcher"));

            Debug.Log($"{Tag} Android Gradle post-processing complete.");
        }

        private static void EnableHardwareAcceleration(string unityLibraryPath)
        {
            string manifestPath = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath)) return;

            string content = File.ReadAllText(manifestPath);
            string updated = Regex.Replace(
                content,
                @"<activity\b[^>]*android:name=""com\.unity3d\.player\.UnityPlayer(?:Game)?Activity""[^>]*>",
                tag => tag.Value.Replace("android:hardwareAccelerated=\"false\"", "android:hardwareAccelerated=\"true\""));
            if (updated == content) return;

            File.WriteAllText(manifestPath, updated);
            Debug.Log($"{Tag} Turned on hardware acceleration for the Unity player Activity so video ads can play.");
        }

        private static void EnsureKeepRules(string unityLibraryPath)
        {
            string rulesPath = Path.Combine(unityLibraryPath, "proguard-unity.txt");
            if (!File.Exists(rulesPath))
            {
                Debug.LogWarning($"{Tag} proguard-unity.txt not found; with Minify on, keep net.empower.mobile.ads.unity.** yourself.");
                return;
            }

            string content = File.ReadAllText(rulesPath);
            if (content.Contains(BridgeKeepRule)) return;

            File.WriteAllText(rulesPath, content + "\n# Empower Mobile Ads (auto-injected)\n" + BridgeKeepRule + "\n");
            Debug.Log($"{Tag} Added the bridge keep rule to proguard-unity.txt.");
        }

        /// <summary>
        /// Enables core library desugaring (and the desugar runtime dependency) in the given
        /// module's build.gradle if not already present. Idempotent.
        /// </summary>
        private static void EnableCoreLibraryDesugaring(string modulePath)
        {
            string buildGradlePath = Path.Combine(modulePath, "build.gradle");
            if (!File.Exists(buildGradlePath))
            {
                Debug.LogWarning($"{Tag} {Path.GetFileName(modulePath)}/build.gradle not found; cannot enable desugaring.");
                return;
            }

            string content = File.ReadAllText(buildGradlePath);
            if (content.Contains("coreLibraryDesugaringEnabled"))
            {
                Debug.Log($"{Tag} Core library desugaring already enabled in {Path.GetFileName(modulePath)}/build.gradle.");
                return;
            }

            content += @"

// --- Empower Mobile Ads: Core Library Desugaring (auto-injected) ---
android {
    compileOptions {
        coreLibraryDesugaringEnabled true
    }
}

dependencies {
    coreLibraryDesugaring 'com.android.tools:desugar_jdk_libs:" + DesugarJdkLibsVersion + @"'
}
";
            File.WriteAllText(buildGradlePath, content);
            Debug.Log($"{Tag} Enabled core library desugaring in {Path.GetFileName(modulePath)}/build.gradle.");
        }

        /// <summary>
        /// Adds the Empower (and required ad-network) Maven repositories to the root
        /// settings.gradle or build.gradle so Gradle can resolve the SDK and its transitive deps.
        /// </summary>
        private static void InjectMavenRepository(string rootPath)
        {
            // Unity 2022+ uses settings.gradle for repository declarations.
            // Older versions use the root build.gradle allprojects block.
            string settingsPath = Path.Combine(rootPath, "settings.gradle");
            string rootBuildPath = Path.Combine(rootPath, "build.gradle");

            if (File.Exists(settingsPath))
            {
                string content = File.ReadAllText(settingsPath);
                string block = BuildRepoLines(content);
                if (string.IsNullOrEmpty(block))
                {
                    Debug.Log($"{Tag} Maven repos already present in settings.gradle.");
                    return;
                }

                // Insert into dependencyResolutionManagement { repositories { ... } }
                if (content.Contains("dependencyResolutionManagement"))
                {
                    var match = Regex.Match(content,
                        @"(dependencyResolutionManagement\s*\{[^}]*repositories\s*\{)",
                        RegexOptions.Singleline);

                    if (match.Success)
                    {
                        int insertPos = match.Index + match.Length;
                        content = content.Insert(insertPos, "\n" + block);
                        File.WriteAllText(settingsPath, content);
                        Debug.Log($"{Tag} Added Maven repos to settings.gradle (dependencyResolutionManagement).");
                        return;
                    }
                }

                // Fallback: append a repositories block
                content += $"\n// Empower Mobile Ads\ndependencyResolutionManagement {{\n    repositories {{\n{block}\n    }}\n}}\n";
                File.WriteAllText(settingsPath, content);
                Debug.Log($"{Tag} Appended Maven repos to settings.gradle.");
            }
            else if (File.Exists(rootBuildPath))
            {
                string content = File.ReadAllText(rootBuildPath);
                string block = BuildRepoLines(content);
                if (string.IsNullOrEmpty(block))
                {
                    Debug.Log($"{Tag} Maven repos already present in root build.gradle.");
                    return;
                }

                // Insert into allprojects { repositories { ... } }
                var match = Regex.Match(content,
                    @"(allprojects\s*\{[^}]*repositories\s*\{)",
                    RegexOptions.Singleline);

                if (match.Success)
                {
                    int insertPos = match.Index + match.Length;
                    content = content.Insert(insertPos, "\n" + block);
                    File.WriteAllText(rootBuildPath, content);
                    Debug.Log($"{Tag} Added Maven repos to root build.gradle.");
                }
                else
                {
                    Debug.LogWarning($"{Tag} Could not find allprojects/repositories block in root build.gradle. " +
                        "Add the Empower and AppLovin Maven repos manually.");
                }
            }
        }

        /// <summary>
        /// Returns the Gradle <c>maven { ... }</c> lines for every repo in <see cref="MavenRepos"/>
        /// not already present in <paramref name="existingContent"/>, or an empty string if all
        /// are present.
        /// </summary>
        private static string BuildRepoLines(string existingContent)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string url in MavenRepos)
            {
                if (existingContent.Contains(url)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"        maven {{ url = uri(\"{url}\") }}");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Adds the Empower SDK and required transitive dependencies to the
        /// unityLibrary module's build.gradle, and enables core library desugaring
        /// which is required by the SDK's Java 11+ bytecode.
        /// </summary>
        private static void InjectDependencies(string unityLibraryPath)
        {
            string buildGradlePath = Path.Combine(unityLibraryPath, "build.gradle");
            if (!File.Exists(buildGradlePath))
            {
                Debug.LogError($"{Tag} unityLibrary/build.gradle not found at: {buildGradlePath}");
                return;
            }

            string content = File.ReadAllText(buildGradlePath);
            if (content.Contains("empower-mobile-ads"))
            {
                // An incremental build reuses the Gradle project of the build before it, so a
                // package update has to move the version that is already written there.
                string updated = System.Text.RegularExpressions.Regex.Replace(
                    content,
                    @"(net\.empower\.mobile\.ads:empower-mobile-ads(?:-mediation)?:)[0-9][0-9A-Za-z.\-]*",
                    "${1}" + EmpowerSdkVersion);
                if (updated != content)
                {
                    File.WriteAllText(buildGradlePath, updated);
                    Debug.Log($"{Tag} Moved the Empower dependencies in unityLibrary/build.gradle to {EmpowerSdkVersion}.");
                }
                else
                {
                    Debug.Log($"{Tag} Empower dependencies already in unityLibrary/build.gradle.");
                }
                return;
            }

            // Append everything at the end of the file.
            // Groovy merges multiple android{} and dependencies{} blocks automatically,
            // so this is safer than trying to inject into the middle of existing blocks.
            // Only declare the SDK itself — transitive deps (appcompat, media3, lifecycle, etc.)
            // are resolved automatically from the SDK's POM via the Maven repo.
            string injection = $@"

// --- Empower Mobile Ads SDK (auto-injected) ---
android {{
    compileOptions {{
        coreLibraryDesugaringEnabled true
    }}
}}

dependencies {{
    implementation('net.empower.mobile.ads:empower-mobile-ads:{EmpowerSdkVersion}') {{
        // Exclude Jetpack Compose — the Unity bridge uses the View/Java API only.
        // Compose is a massive dependency tree that causes OOM in Unity's Gradle 7.2.
        exclude group: 'androidx.compose.runtime'
        exclude group: 'androidx.compose.ui'
        exclude group: 'androidx.compose.foundation'
        exclude group: 'androidx.compose'
    }}
    // Mediation adapters for AppLovin MAX and Google. Needs minSdk 24 and compileSdk 35.
    implementation 'net.empower.mobile.ads:empower-mobile-ads-mediation:{EmpowerSdkVersion}'
    // compileOnly: the Java bridge's MockResponseInterceptor implements okhttp3.Interceptor.
    // OkHttp ships inside the SDK at runtime (implementation-scoped), so it is needed only
    // on the compile classpath here. Keep the version aligned with the SDK's bundled copy.
    compileOnly 'com.squareup.okhttp3:okhttp:4.12.0'
    coreLibraryDesugaring 'com.android.tools:desugar_jdk_libs:{DesugarJdkLibsVersion}'
}}
";
            content += injection;
            File.WriteAllText(buildGradlePath, content);
            Debug.Log($"{Tag} Injected Empower dependencies into unityLibrary/build.gradle.");
        }

        /// <summary>
        /// Raises the Gradle heap to 8 GB when gradle.properties sets a smaller one in megabytes.
        /// </summary>
        private static void EnsureGradleProperties(string rootPath)
        {
            string propsPath = Path.Combine(rootPath, "gradle.properties");
            string content = File.Exists(propsPath) ? File.ReadAllText(propsPath) : "";

            bool modified = false;

            // Replace or add org.gradle.jvmargs with 8GB heap
            if (content.Contains("org.gradle.jvmargs"))
            {
                var match = Regex.Match(content, @"org\.gradle\.jvmargs\s*=\s*.*-Xmx(\d+)m");
                if (match.Success && int.Parse(match.Groups[1].Value) < 8192)
                {
                    content = Regex.Replace(content, @"-Xmx\d+m", "-Xmx8192m");
                    modified = true;
                }
            }
            else
            {
                content += "\norg.gradle.jvmargs=-Xmx8192m -Dfile.encoding=UTF-8\n";
                modified = true;
            }

            if (modified)
            {
                File.WriteAllText(propsPath, content);
                Debug.Log($"{Tag} Updated gradle.properties (heap).");
            }
        }
    }
#endif
}
#endif
