using System;

namespace Empower.MobileAds
{
    /// <summary>
    /// Defines the privacy mode for ad personalization.
    /// </summary>
    public enum PrivacyMode
    {
        Automatic,
        NonPersonalized,
        Manual
    }

    /// <summary>
    /// Extension methods for <see cref="PrivacyMode"/>.
    /// </summary>
    public static class PrivacyModeExtensions
    {
        /// <summary>
        /// Converts the privacy mode to its native SDK string representation.
        /// </summary>
        /// <param name="mode">The privacy mode to convert.</param>
        /// <returns>The lowercase native string (e.g. "nonPersonalized").</returns>
        public static string ToNativeString(this PrivacyMode mode)
        {
            switch (mode)
            {
                case PrivacyMode.Automatic: return "automatic";
                case PrivacyMode.NonPersonalized: return "nonPersonalized";
                case PrivacyMode.Manual: return "manual";
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown PrivacyMode value.");
            }
        }
    }
}
