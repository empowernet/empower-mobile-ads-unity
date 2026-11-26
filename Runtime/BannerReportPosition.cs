namespace Empower.MobileAds
{
    /// <summary>
    /// Where a banner shows the flag that lets the user report the ad. Empower turns the flag on
    /// for each zone; this only moves it. Android only for now.
    /// </summary>
    /// <remarks>
    /// A floating position draws the flag over a corner of the banner container. A row position
    /// gives the flag a row of its own inside the container, above or below the ad.
    /// </remarks>
    public enum BannerReportPosition
    {
        /// <summary>Keep the position Empower set for the zone.</summary>
        Default = 0,
        TopLeftFloating = 1,
        TopLeftRow = 2,
        TopRightFloating = 3,
        TopRightRow = 4,
        BottomLeftFloating = 5,
        BottomLeftRow = 6,
        BottomRightFloating = 7,
        BottomRightRow = 8
    }
}
