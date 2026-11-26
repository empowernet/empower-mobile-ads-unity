using System;

namespace Empower.MobileAds
{
    /// <summary>
    /// Defines the log verbosity level for the Empower Ads SDK.
    /// </summary>
    public enum EmpowerLogLevel
    {
        All,
        Default,
        Error,
        Warning,
        None
    }

    /// <summary>
    /// Extension methods for <see cref="EmpowerLogLevel"/>.
    /// </summary>
    public static class EmpowerLogLevelExtensions
    {
        /// <summary>
        /// Converts the log level to its native SDK string representation.
        /// </summary>
        /// <param name="level">The log level to convert.</param>
        /// <returns>The lowercase native string (e.g. "warning").</returns>
        public static string ToNativeString(this EmpowerLogLevel level)
        {
            switch (level)
            {
                case EmpowerLogLevel.All: return "all";
                case EmpowerLogLevel.Default: return "default";
                case EmpowerLogLevel.Error: return "error";
                case EmpowerLogLevel.Warning: return "warning";
                case EmpowerLogLevel.None: return "none";
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown EmpowerLogLevel value.");
            }
        }
    }
}
