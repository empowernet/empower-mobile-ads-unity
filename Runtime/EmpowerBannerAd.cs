using System;
using UnityEngine;
using UnityEngine.Events;

namespace Empower.MobileAds
{
    /// <summary>
    /// Component for displaying a banner ad. Attach to a GameObject in your scene.
    /// The banner is rendered as a native overlay on top of the Unity view.
    /// </summary>
    /// <remarks>
    /// <para>
    /// By default the banner loads automatically when <see cref="Start"/> runs.
    /// Set <see cref="_autoLoad"/> to <c>false</c> in the Inspector if you want to
    /// call <see cref="Load"/> manually at a later time.
    /// </para>
    /// <para>
    /// The component automatically pauses the banner when the GameObject is disabled
    /// and resumes it when re-enabled, keeping the native overlay in sync with the
    /// Unity object lifecycle. When the GameObject is destroyed the banner is fully
    /// released on the native side.
    /// </para>
    /// </remarks>
    public class EmpowerBannerAd : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector fields
        // ------------------------------------------------------------------ //

        [Header("Banner Configuration")]

        [Tooltip("The zone ID for this banner ad.")]
        [SerializeField] private string _zoneId;

        [Tooltip("Banner width in dp/points.")]
        [SerializeField] private int _width = 320;

        [Tooltip("Banner height in dp/points.")]
        [SerializeField] private int _height = 50;

        [Tooltip("Load the banner automatically when this component starts.")]
        [SerializeField] private bool _autoLoad = true;

        [Header("Events")]

        [Tooltip("Invoked when the ad status changes. Inspect AdStatus for possible values.")]
        [SerializeField] private UnityEvent<AdStatus> _onStatusChanged;

        // ------------------------------------------------------------------ //
        //  Public properties
        // ------------------------------------------------------------------ //

        /// <summary>
        /// The zone ID that identifies this banner placement on the Empower dashboard.
        /// </summary>
        public string ZoneId
        {
            get => _zoneId;
            set => _zoneId = value;
        }

        /// <summary>
        /// Banner width in density-independent pixels (dp on Android, points on iOS).
        /// </summary>
        public int Width
        {
            get => _width;
            set => _width = value;
        }

        /// <summary>
        /// Banner height in density-independent pixels (dp on Android, points on iOS).
        /// </summary>
        public int Height
        {
            get => _height;
            set => _height = value;
        }

        // ------------------------------------------------------------------ //
        //  C# events
        // ------------------------------------------------------------------ //

        /// <summary>
        /// C# event raised whenever the banner ad's status changes.
        /// Subscribe to this instead of (or in addition to) the Inspector
        /// <see cref="_onStatusChanged"/> UnityEvent.
        /// </summary>
        public event Action<AdStatus> OnStatusChanged;

        // ------------------------------------------------------------------ //
        //  Private state
        // ------------------------------------------------------------------ //

        private bool _isLoaded;

        // ------------------------------------------------------------------ //
        //  MonoBehaviour lifecycle
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Subscribes to native banner status callbacks and optionally triggers
        /// an automatic load if <see cref="_autoLoad"/> is <c>true</c> and a
        /// valid <see cref="ZoneId"/> is configured.
        /// </summary>
        void Start()
        {
            EmpowerAds.OnBannerStatusChanged += HandleBannerStatus;

            if (_autoLoad && !string.IsNullOrEmpty(_zoneId))
            {
                Load();
            }
        }

        /// <summary>
        /// Unsubscribes from native callbacks and destroys the banner on the
        /// native side if one was loaded.
        /// </summary>
        void OnDestroy()
        {
            EmpowerAds.OnBannerStatusChanged -= HandleBannerStatus;

            if (_isLoaded)
            {
                EmpowerAds.DestroyBannerZone(_zoneId);
            }
        }

        /// <summary>
        /// Resumes the native banner overlay when the GameObject is re-enabled.
        /// </summary>
        void OnEnable()
        {
            if (_isLoaded)
                EmpowerAds.ResumeBannerZone(_zoneId);
        }

        /// <summary>
        /// Pauses the native banner overlay when the GameObject is disabled,
        /// hiding it without releasing resources.
        /// </summary>
        void OnDisable()
        {
            if (_isLoaded)
                EmpowerAds.PauseBannerZone(_zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading a banner ad for the configured <see cref="ZoneId"/>.
        /// Results are delivered through <see cref="OnStatusChanged"/> and the
        /// Inspector <see cref="_onStatusChanged"/> UnityEvent.
        /// </summary>
        /// <remarks>
        /// This method is a no-op if <see cref="ZoneId"/> is null or empty;
        /// an error is logged to the Unity console instead.
        /// </remarks>
        public void Load()
        {
            if (string.IsNullOrEmpty(_zoneId))
            {
                Debug.LogError("[EmpowerBannerAd] ZoneId is not set.");
                return;
            }

            EmpowerAds.LoadBannerAd(_zoneId, _width, _height);
            _isLoaded = true;
        }

        /// <summary>
        /// Destroys the native banner ad and releases its resources.
        /// After calling this you must call <see cref="Load"/> again to show
        /// another banner in this zone.
        /// </summary>
        public void Destroy()
        {
            if (_isLoaded)
            {
                EmpowerAds.DestroyBannerZone(_zoneId);
                _isLoaded = false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Event handling
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Filters incoming banner status callbacks by zone ID and forwards
        /// matching events to both the C# event and the Inspector UnityEvent.
        /// </summary>
        /// <param name="status">The new ad status.</param>
        /// <param name="zoneId">The zone ID the status applies to.</param>
        private void HandleBannerStatus(AdStatus status, string zoneId)
        {
            if (zoneId != _zoneId) return;

            OnStatusChanged?.Invoke(status);
            _onStatusChanged?.Invoke(status);
        }
    }
}
