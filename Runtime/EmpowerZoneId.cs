using UnityEngine;

namespace Empower.MobileAds
{
    /// <summary>
    /// Represents a platform-aware ad zone identifier.
    /// Allows partners to specify separate Android and iOS zone IDs in one place.
    /// Implicitly converts to <c>string</c>, returning the correct ID for the
    /// current platform — so it can be passed directly to any SDK method that
    /// accepts a zone ID string.
    /// </summary>
    /// <example>
    /// <code>
    /// var banner = new EmpowerZoneId(android: "100001", iOS: "200001");
    /// EmpowerAds.LoadBannerAd(banner, BannerPosition.BottomCenter);
    ///
    /// var interstitial = new EmpowerZoneId(android: "100002", iOS: "200002");
    /// EmpowerAds.LoadInterstitialAd(interstitial);
    /// EmpowerAds.ShowInterstitial(interstitial);
    /// </code>
    /// </example>
    public class EmpowerZoneId
    {
        /// <summary>The zone ID used on Android.</summary>
        public string AndroidZoneId { get; private set; }

        /// <summary>The zone ID used on iOS.</summary>
        public string IOSZoneId { get; private set; }

        /// <summary>
        /// Returns the zone ID for the current platform.
        /// In the editor, returns Android by default (or iOS if Android is empty).
        /// </summary>
        public string Id
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return IOSZoneId;
#elif UNITY_ANDROID && !UNITY_EDITOR
                return AndroidZoneId;
#else
                return !string.IsNullOrEmpty(AndroidZoneId)
                    ? AndroidZoneId
                    : IOSZoneId;
#endif
            }
        }

        /// <summary>
        /// Creates a zone ID with separate values for Android and iOS.
        /// Both parameters are optional — pass only the platform(s) you support.
        /// </summary>
        /// <param name="android">The Android zone ID. Pass <c>null</c> or omit if you don't have an Android app.</param>
        /// <param name="iOS">The iOS zone ID. Pass <c>null</c> or omit if you don't have an iOS app.</param>
        /// <example>
        /// <code>
        /// // Android only
        /// var zone = new EmpowerZoneId(android: "12345");
        ///
        /// // iOS only
        /// var zone = new EmpowerZoneId(iOS: "67890");
        ///
        /// // Both platforms
        /// var zone = new EmpowerZoneId(android: "12345", iOS: "67890");
        ///
        /// // Same ID on both platforms
        /// var zone = EmpowerZoneId.Both("12345");
        /// </code>
        /// </example>
        public EmpowerZoneId(string android = "", string iOS = "")
        {
            AndroidZoneId = android ?? "";
            IOSZoneId = iOS ?? "";
        }

        /// <summary>
        /// Creates a zone ID that is the same on both platforms.
        /// </summary>
        /// <param name="zoneId">The zone ID for both platforms.</param>
        /// <returns>An <see cref="EmpowerZoneId"/> with the same value for Android and iOS.</returns>
        public static EmpowerZoneId Both(string zoneId)
        {
            return new EmpowerZoneId(zoneId ?? "", zoneId ?? "");
        }

        /// <summary>
        /// Implicit conversion to <c>string</c> so <see cref="EmpowerZoneId"/>
        /// can be passed directly to any method expecting a zone ID string.
        /// </summary>
        public static implicit operator string(EmpowerZoneId zone)
        {
            return zone?.Id ?? "";
        }

        public override string ToString() => Id;
    }
}
