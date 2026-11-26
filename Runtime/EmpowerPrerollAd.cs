using System;
using UnityEngine;
using UnityEngine.Events;

namespace Empower.MobileAds
{
    /// <summary>
    /// Component for displaying a preroll video ad. Attach to a GameObject in
    /// your scene.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A preroll ad plays a short video advertisement before the main video
    /// content identified by <see cref="ContentUrl"/>. The SDK handles the
    /// transition from the ad to the content automatically on the native side.
    /// </para>
    /// <para>
    /// By default the preroll loads automatically when <see cref="Start"/> runs.
    /// Set <see cref="_autoLoad"/> to <c>false</c> in the Inspector if you want
    /// to call <see cref="Load"/> manually at a later time.
    /// </para>
    /// <para>
    /// The component automatically pauses the preroll when the GameObject is
    /// disabled and resumes it when re-enabled, keeping the native player in
    /// sync with the Unity object lifecycle. When the GameObject is destroyed
    /// the preroll is fully released on the native side.
    /// </para>
    /// </remarks>
    public class EmpowerPrerollAd : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector fields
        // ------------------------------------------------------------------ //

        [Header("Preroll Configuration")]

        [Tooltip("The zone ID for this preroll ad.")]
        [SerializeField] private string _zoneId;

        [Tooltip("The URL of the video content that will play after the preroll ad.")]
        [SerializeField] private string _contentUrl;

        [Tooltip("Whether the preroll should start muted.")]
        [SerializeField] private bool _muted = false;

        [Tooltip("Load the preroll automatically when this component starts.")]
        [SerializeField] private bool _autoLoad = true;

        [Header("Events")]

        [Tooltip("Invoked when the ad status changes. Inspect AdStatus for possible values.")]
        [SerializeField] private UnityEvent<AdStatus> _onStatusChanged;

        [Tooltip("Invoked for preroll lifecycle events such as \"ready\", \"started\", \"completed\", etc.")]
        [SerializeField] private UnityEvent<string> _onPrerollEvent;

        // ------------------------------------------------------------------ //
        //  Public properties
        // ------------------------------------------------------------------ //

        /// <summary>
        /// The zone ID that identifies this preroll placement on the Empower dashboard.
        /// </summary>
        public string ZoneId
        {
            get => _zoneId;
            set => _zoneId = value;
        }

        /// <summary>
        /// The URL of the video content that will play after the preroll ad finishes.
        /// This is required and must be set before calling <see cref="Load"/>.
        /// </summary>
        public string ContentUrl
        {
            get => _contentUrl;
            set => _contentUrl = value;
        }

        /// <summary>
        /// Whether the preroll video should start muted.
        /// </summary>
        public bool Muted
        {
            get => _muted;
            set => _muted = value;
        }

        // ------------------------------------------------------------------ //
        //  C# events
        // ------------------------------------------------------------------ //

        /// <summary>
        /// C# event raised whenever the preroll ad's status changes.
        /// Subscribe to this instead of (or in addition to) the Inspector
        /// <see cref="_onStatusChanged"/> UnityEvent.
        /// </summary>
        public event Action<AdStatus> OnStatusChanged;

        /// <summary>
        /// C# event raised for preroll lifecycle events.
        /// <para>
        /// Parameters: <c>(string eventName, string error)</c>.
        /// <c>eventName</c> contains the lifecycle event (e.g. "ready",
        /// "started", "completed", "error"). <c>error</c> is non-null only
        /// when <c>eventName</c> is "error" or a failure-related event.
        /// </para>
        /// </summary>
        public event Action<string, string> OnPrerollEvent;

        // ------------------------------------------------------------------ //
        //  Private state
        // ------------------------------------------------------------------ //

        private bool _isLoaded;

        // ------------------------------------------------------------------ //
        //  MonoBehaviour lifecycle
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Subscribes to native preroll callbacks and optionally triggers an
        /// automatic load if <see cref="_autoLoad"/> is <c>true</c> and both
        /// <see cref="ZoneId"/> and <see cref="ContentUrl"/> are configured.
        /// </summary>
        void Start()
        {
            EmpowerAds.OnPrerollStatusChanged += HandlePrerollStatus;
            EmpowerAds.OnPrerollEvent += HandlePrerollEvent;

            if (_autoLoad && !string.IsNullOrEmpty(_zoneId) && !string.IsNullOrEmpty(_contentUrl))
            {
                Load();
            }
        }

        /// <summary>
        /// Unsubscribes from native callbacks and destroys the preroll on the
        /// native side if one was loaded.
        /// </summary>
        void OnDestroy()
        {
            EmpowerAds.OnPrerollStatusChanged -= HandlePrerollStatus;
            EmpowerAds.OnPrerollEvent -= HandlePrerollEvent;

            if (_isLoaded)
            {
                EmpowerAds.DestroyPreroll(_zoneId);
            }
        }

        /// <summary>
        /// Resumes the native preroll player when the GameObject is re-enabled.
        /// </summary>
        void OnEnable()
        {
            if (_isLoaded)
                EmpowerAds.ResumePreroll(_zoneId);
        }

        /// <summary>
        /// Pauses the native preroll player when the GameObject is disabled.
        /// </summary>
        void OnDisable()
        {
            if (_isLoaded)
                EmpowerAds.PausePreroll(_zoneId);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Begins loading a preroll ad for the configured <see cref="ZoneId"/>
        /// and <see cref="ContentUrl"/>.
        /// Results are delivered through <see cref="OnStatusChanged"/>,
        /// <see cref="OnPrerollEvent"/>, and the corresponding Inspector
        /// UnityEvents.
        /// </summary>
        /// <remarks>
        /// This method logs an error and returns early if <see cref="ZoneId"/>
        /// or <see cref="ContentUrl"/> is null or empty.
        /// </remarks>
        public void Load()
        {
            if (string.IsNullOrEmpty(_zoneId))
            {
                Debug.LogError("[EmpowerPrerollAd] ZoneId is not set.");
                return;
            }

            if (string.IsNullOrEmpty(_contentUrl))
            {
                Debug.LogError("[EmpowerPrerollAd] ContentUrl is not set.");
                return;
            }

            EmpowerAds.LoadPrerollAd(_zoneId, _contentUrl, _muted);
            _isLoaded = true;
        }

        /// <summary>
        /// Pauses the currently playing preroll ad.
        /// Has no effect if the preroll has not been loaded.
        /// </summary>
        public void Pause()
        {
            if (_isLoaded)
                EmpowerAds.PausePreroll(_zoneId);
        }

        /// <summary>
        /// Resumes a previously paused preroll ad.
        /// Has no effect if the preroll has not been loaded.
        /// </summary>
        public void Resume()
        {
            if (_isLoaded)
                EmpowerAds.ResumePreroll(_zoneId);
        }

        /// <summary>
        /// Destroys the native preroll ad and releases its resources.
        /// After calling this you must call <see cref="Load"/> again to play
        /// another preroll in this zone.
        /// </summary>
        public void Destroy()
        {
            if (_isLoaded)
            {
                EmpowerAds.DestroyPreroll(_zoneId);
                _isLoaded = false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Event handling
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Filters incoming preroll status callbacks by zone ID and forwards
        /// matching events to both the C# event and the Inspector UnityEvent.
        /// </summary>
        /// <param name="status">The new ad status.</param>
        /// <param name="zoneId">The zone ID the status applies to.</param>
        private void HandlePrerollStatus(AdStatus status, string zoneId)
        {
            if (zoneId != _zoneId) return;

            OnStatusChanged?.Invoke(status);
            _onStatusChanged?.Invoke(status);
        }

        /// <summary>
        /// Filters incoming preroll lifecycle events by zone ID and forwards
        /// matching events to both the C# events and the Inspector UnityEvent.
        /// </summary>
        /// <param name="eventName">
        /// The lifecycle event name (e.g. "ready", "started", "completed", "error").
        /// </param>
        /// <param name="zoneId">The zone ID the event applies to.</param>
        /// <param name="error">
        /// Error details when the event represents a failure; <c>null</c> otherwise.
        /// </param>
        private void HandlePrerollEvent(string eventName, string zoneId, string error)
        {
            if (zoneId != _zoneId) return;

            OnPrerollEvent?.Invoke(eventName, error);
            _onPrerollEvent?.Invoke(eventName);
        }
    }
}
