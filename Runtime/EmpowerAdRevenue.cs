using System;

namespace Empower.MobileAds
{
    /// <summary>
    /// The revenue of one paid ad impression, delivered through
    /// <see cref="EmpowerAds.OnAdRevenuePaid"/>.
    /// </summary>
    /// <remarks>
    /// The value is an estimate the ad network supplies when the impression is recorded. It does
    /// not reconcile exactly with AdMob, Ad Manager or AppLovin reporting. Android only for now.
    /// </remarks>
    public sealed class EmpowerAdRevenue
    {
        /// <summary>
        /// Format of the ad that was paid for: <c>banner</c>, <c>native</c>, <c>interstitial</c>,
        /// <c>rewarded</c> or <c>app_open</c>.
        /// </summary>
        public string AdFormat { get; }

        /// <summary>The Empower zone the ad was loaded for.</summary>
        public string ZoneId { get; }

        /// <summary>
        /// The ad platform that reported the revenue: <c>Google AdManager</c>, <c>Google AdMob</c>
        /// or <c>AppLovin</c>.
        /// </summary>
        public string Provider { get; }

        /// <summary>The ad unit of the provider that served the impression.</summary>
        public string AdUnitId { get; }

        /// <summary>
        /// Revenue of this impression in micro units of <see cref="CurrencyCode"/>.
        /// 1,000,000 micros are one currency unit.
        /// </summary>
        public long ValueMicros { get; }

        /// <summary>Revenue of this impression in whole units of <see cref="CurrencyCode"/>.</summary>
        public double Value => ValueMicros / 1000000.0;

        /// <summary>
        /// ISO 4217 currency code of the value. Google reports in the currency of the payment
        /// account and AppLovin always in USD, so check this before adding values up.
        /// </summary>
        public string CurrencyCode { get; }

        /// <summary>Unix time in milliseconds at which the SDK received the revenue event.</summary>
        public long EventTimeMillis { get; }

        internal EmpowerAdRevenue(string adFormat, string zoneId, string provider, string adUnitId,
            long valueMicros, string currencyCode, long eventTimeMillis)
        {
            AdFormat = adFormat ?? "";
            ZoneId = zoneId ?? "";
            Provider = provider ?? "";
            AdUnitId = adUnitId ?? "";
            ValueMicros = valueMicros;
            CurrencyCode = currencyCode ?? "";
            EventTimeMillis = eventTimeMillis;
        }

        public override string ToString()
        {
            return $"EmpowerAdRevenue(adFormat={AdFormat}, zoneId={ZoneId}, provider={Provider}, " +
                   $"adUnitId={AdUnitId}, valueMicros={ValueMicros}, currencyCode={CurrencyCode})";
        }
    }
}
