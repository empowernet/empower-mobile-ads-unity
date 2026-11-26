using System;

namespace Empower.MobileAds
{
    /// <summary>
    /// Represents the status of an ad, matching the native SDK's AdStatus values.
    /// </summary>
    public enum AdStatus
    {
        Undefined,
        Initializing,
        Ready,
        Failed,
        WillLeave,
        Skipped,
        Shown,
        CompletePlaying,
        Rewarded,
        Used,
        Active,
        Clicked,
        Closed,
        Impression
    }

    /// <summary>
    /// Extension methods for <see cref="AdStatus"/>.
    /// </summary>
    public static class AdStatusExtensions
    {
        /// <summary>
        /// Parses a camelCase string from the native SDK into an <see cref="AdStatus"/> value.
        /// </summary>
        /// <param name="value">The camelCase string to parse (e.g. "completePlaying").</param>
        /// <returns>The corresponding <see cref="AdStatus"/> value.</returns>
        /// <exception cref="ArgumentException">Thrown when the string does not match any known status.</exception>
        public static AdStatus FromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return AdStatus.Undefined;

            switch (value)
            {
                case "undefined": return AdStatus.Undefined;
                case "initializing": return AdStatus.Initializing;
                case "ready": return AdStatus.Ready;
                case "failed": return AdStatus.Failed;
                case "willLeave": return AdStatus.WillLeave;
                case "skipped": return AdStatus.Skipped;
                case "shown": return AdStatus.Shown;
                case "completePlaying": return AdStatus.CompletePlaying;
                case "rewarded": return AdStatus.Rewarded;
                case "used": return AdStatus.Used;
                case "active": return AdStatus.Active;
                case "clicked": return AdStatus.Clicked;
                case "closed": return AdStatus.Closed;
                case "impression": return AdStatus.Impression;
                default:
                    throw new ArgumentException($"Unknown AdStatus value: {value}", nameof(value));
            }
        }
    }
}
