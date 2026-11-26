namespace Empower.MobileAds
{
    /// <summary>
    /// Specifies where the banner ad should be positioned on screen.
    /// </summary>
    public enum BannerPosition
    {
        /// <summary>Top-left corner, respecting safe area.</summary>
        TopLeft = 0,

        /// <summary>Top center, respecting safe area.</summary>
        TopCenter = 1,

        /// <summary>Top-right corner, respecting safe area.</summary>
        TopRight = 2,

        /// <summary>Center-left edge, vertically centered.</summary>
        CenterLeft = 3,

        /// <summary>Dead center of the screen.</summary>
        Centered = 4,

        /// <summary>Center-right edge, vertically centered.</summary>
        CenterRight = 5,

        /// <summary>Bottom-left corner, respecting safe area.</summary>
        BottomLeft = 6,

        /// <summary>Bottom center, respecting safe area (default).</summary>
        BottomCenter = 7,

        /// <summary>Bottom-right corner, respecting safe area.</summary>
        BottomRight = 8
    }
}
