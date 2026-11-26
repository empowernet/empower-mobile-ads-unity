#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Empower.MobileAds.Editor
{
    /// <summary>
    /// Exports the Empower Mobile Ads package as a .unitypackage file.
    /// Accessible via Empower > Mobile Ads > Export .unitypackage in the Unity menu bar.
    /// </summary>
    public static class EmpowerAdsPackageExporter
    {
        private const string Tag = "[Empower Mobile Ads]";

        [MenuItem("Empower/Mobile Ads/Export .unitypackage")]
        public static void ExportPackage()
        {
            // Determine the package root — works whether installed via UPM or .unitypackage
            string packagePath = FindPackageRoot();
            if (string.IsNullOrEmpty(packagePath))
            {
                EditorUtility.DisplayDialog(
                    "Empower Mobile Ads",
                    "Could not locate the Empower Mobile Ads package files.\n\n" +
                    "If using UPM, ensure the package is referenced in manifest.json.\n" +
                    "If using .unitypackage, ensure files are under Assets/EmpowerMobileAds/.",
                    "OK");
                return;
            }

            Debug.Log($"{Tag} Package root found at: {packagePath}");

            // Collect all exportable assets
            List<string> assetPaths = new List<string>();
            CollectAssets(packagePath, assetPaths);

            if (assetPaths.Count == 0)
            {
                EditorUtility.DisplayDialog(
                    "Empower Mobile Ads",
                    "No assets found to export.",
                    "OK");
                return;
            }

            Debug.Log($"{Tag} Found {assetPaths.Count} assets to export.");

            // Read version from package.json
            string version = "1.0.0";
            string pkgJsonPath = Path.Combine(packagePath, "package.json");
            if (File.Exists(pkgJsonPath))
            {
                string json = File.ReadAllText(pkgJsonPath);
                // Simple version extraction without JSON dependency
                var match = System.Text.RegularExpressions.Regex.Match(
                    json, @"""version""\s*:\s*""([^""]+)""");
                if (match.Success)
                    version = match.Groups[1].Value;
            }

            // Ask for save location
            string defaultName = $"EmpowerMobileAds-{version}.unitypackage";
            string savePath = EditorUtility.SaveFilePanel(
                "Export Empower Mobile Ads",
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
                defaultName,
                "unitypackage");

            if (string.IsNullOrEmpty(savePath))
                return; // User cancelled

            // Export
            AssetDatabase.ExportPackage(
                assetPaths.ToArray(),
                savePath,
                ExportPackageOptions.Default);

            Debug.Log($"{Tag} Exported {assetPaths.Count} assets to: {savePath}");
            EditorUtility.DisplayDialog(
                "Empower Mobile Ads",
                $"Successfully exported v{version} ({assetPaths.Count} assets).\n\n{savePath}",
                "OK");

            // Reveal in Finder/Explorer
            EditorUtility.RevealInFinder(savePath);
        }

        /// <summary>
        /// Finds the package root, checking both UPM (Packages/) and .unitypackage (Assets/) locations.
        /// </summary>
        private static string FindPackageRoot()
        {
            // Check UPM location first
            string upmPath = "Packages/net.empower.mobile.ads";
            string resolvedPath = Path.GetFullPath(upmPath);
            if (Directory.Exists(resolvedPath) && File.Exists(Path.Combine(resolvedPath, "package.json")))
                return upmPath;

            // Check Assets location (.unitypackage installation)
            string assetsPath = "Assets/EmpowerMobileAds";
            if (Directory.Exists(assetsPath) && File.Exists(Path.Combine(assetsPath, "package.json")))
                return assetsPath;

            return null;
        }

        /// <summary>
        /// Recursively collects all asset paths under the given root, excluding meta files,
        /// hidden folders, and test/tool directories.
        /// </summary>
        private static void CollectAssets(string root, List<string> assetPaths)
        {
            string[] skipDirs = { "TestProject~", "Documentation~", "tools", ".git", "build" };

            // For UPM packages, AssetDatabase.FindAssets won't find Samples~ content.
            // We enumerate the actual directory and register paths that AssetDatabase knows about.
            string fullRoot = Path.GetFullPath(root);

            string[] guids = AssetDatabase.FindAssets("", new[] { root });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                    continue;

                // Skip unwanted directories
                bool skip = false;
                foreach (string s in skipDirs)
                {
                    if (path.Contains(s))
                    {
                        skip = true;
                        break;
                    }
                }
                if (skip) continue;

                // Only include files (not folders)
                if (!AssetDatabase.IsValidFolder(path))
                    assetPaths.Add(path);
            }
        }
    }
}
#endif
