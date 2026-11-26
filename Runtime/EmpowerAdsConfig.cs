using System;
using UnityEngine;

namespace Empower.MobileAds
{
    /// <summary>
    /// Configuration settings for the Empower Mobile Ads SDK.
    /// </summary>
    public class EmpowerAdsConfig
    {
        /// <summary>
        /// The Android application ad identifier.
        /// </summary>
        public string AndroidAppAdIdentifier { get; private set; }

        /// <summary>
        /// The iOS application ad identifier.
        /// </summary>
        public string IOSAppAdIdentifier { get; private set; }

        /// <summary>
        /// Returns the app ad identifier for the current platform.
        /// In the editor, returns Android identifier by default (or iOS if Android is empty).
        /// </summary>
        public string AppAdIdentifier
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return IOSAppAdIdentifier;
#elif UNITY_ANDROID && !UNITY_EDITOR
                return AndroidAppAdIdentifier;
#else
                // In editor, prefer Android; fall back to iOS
                return !string.IsNullOrEmpty(AndroidAppAdIdentifier)
                    ? AndroidAppAdIdentifier
                    : IOSAppAdIdentifier;
#endif
            }
        }

        /// <summary>
        /// Enables or disables debug mode. Default is <c>false</c>.
        /// </summary>
        public bool DebugMode { get; set; } = false;

        /// <summary>
        /// The log verbosity level. Default is <see cref="EmpowerLogLevel.Default"/>.
        /// </summary>
        public EmpowerLogLevel LogLevel { get; set; } = EmpowerLogLevel.Default;

        /// <summary>
        /// The privacy mode for ad personalization. Default is <see cref="PrivacyMode.Manual"/>.
        /// </summary>
        public PrivacyMode PrivacyMode { get; set; } = PrivacyMode.Manual;

        /// <summary>
        /// An optional variant identifier for A/B testing or configuration variants.
        /// </summary>
        public string Variant { get; set; } = null;

        /// <summary>
        /// Optional ext string sent with the ad configuration request, for example
        /// <c>level=3</c>. Change it later with <see cref="EmpowerAds.SetExt"/>. Android only for now.
        /// </summary>
        public string Ext { get; set; } = null;

        /// <summary>
        /// Optional appview JSON used to mock the ad-configuration response instead of contacting the
        /// live backend. When non-empty, it is registered as a network interceptor before SDK init
        /// (Android only) — useful for testing every ad format against known test ad units. Leave
        /// null/empty for normal live operation.
        /// </summary>
        public string MockAppViewJson { get; set; } = null;

        /// <summary>
        /// Creates a new <see cref="EmpowerAdsConfig"/> with separate Android and iOS app ad identifiers.
        /// Both parameters are optional — pass only the platform(s) you support.
        /// At least one must be provided.
        /// </summary>
        /// <param name="android">The Android application ad identifier. Omit if you don't have an Android app.</param>
        /// <param name="iOS">The iOS application ad identifier. Omit if you don't have an iOS app.</param>
        /// <exception cref="ArgumentException">Thrown when both identifiers are null or empty.</exception>
        /// <example>
        /// <code>
        /// // Android only
        /// var config = new EmpowerAdsConfig(android: "my_android_app");
        ///
        /// // iOS only
        /// var config = new EmpowerAdsConfig(iOS: "my_ios_app");
        ///
        /// // Both platforms
        /// var config = new EmpowerAdsConfig(android: "my_android_app", iOS: "my_ios_app");
        /// </code>
        /// </example>
        public EmpowerAdsConfig(string android = "", string iOS = "")
        {
            if (string.IsNullOrEmpty(android) && string.IsNullOrEmpty(iOS))
                throw new ArgumentException("At least one of android or iOS app ad identifier must be provided.");

            AndroidAppAdIdentifier = android ?? "";
            IOSAppAdIdentifier = iOS ?? "";
        }
    }
}
