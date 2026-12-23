using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Restrictions;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Locomotion
{
    // Turns LocomotionScript on while Destination isn't moving the character (no trip, or the trip is paused), and
    // MovementRestrictionsScript isn't disabling it; off otherwise. So while a trip is paused, Locomotion is the character's body:
    // gravity, falls and landings. While Locomotion is airborne it holds Destination paused too, so a trip resumes
    // only once the character has landed. Re-checks when a trip starts or ends, is paused or resumed, when
    // Locomotion goes airborne or lands, and when the restrictions start or stop disabling it.
    public sealed partial class LocomotionToggleScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string LocomotionFieldName = nameof(_locomotion);
        internal const string DestinationFieldName = nameof(_destination);
        internal const string RestrictionsFieldName = nameof(_restrictions);
        internal const string LoggerFieldName = nameof(_logger);

        [SerializeField] LocomotionScript _locomotion;
        [SerializeField] DestinationScript _destination;
        [Tooltip("Optional: while it's disabling the character, Locomotion stays off.")]
        [SerializeField] MovementRestrictionsScript _restrictions;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        ILogger _unityLogger;
        DestinationPause _airbornePause;
        bool _isRefreshingAirbornePause;

        ILogger Logger => _loggerOverride ?? (_logger != null
            ? _logger.Logger
            : _unityLogger ??= new UnityLogger(gameObject));

        void Awake()
        {
            ComponentRefHelper.EnsureHierarchyOrParentComponent(ref _locomotion, nameof(_locomotion), this, Logger);

            // Optional (a character with Locomotion only), so not warned about: found beside Locomotion if not set.
            if (_destination == null && _locomotion != null)
                _locomotion.TryGetComponent(out _destination);

            if (_destination != null)
            {
                var destination = _destination.DestinationController;
                destination.Activated += OnStateChanged;
                destination.Deactivated += OnStateChanged;
                destination.PausedChanged += OnStateChanged;
            }

            if (_locomotion != null)
                _locomotion.LocomotionController.IsAirborneChanged += OnIsAirborneChanged;

            if (_restrictions != null)
                _restrictions.MovementRestrictions.DisabledChanged += OnDisabledChanged;
        }

        // The events only report changes, so apply the starting state once every Awake has run.
        void Start() => OnStateChanged();

        // A pause left held would keep trips paused for good.
        void OnDisable() => ReleaseAirbornePause();

        void OnDestroy()
        {
            if (_destination != null)
            {
                var destination = _destination.DestinationController;
                destination.Activated -= OnStateChanged;
                destination.Deactivated -= OnStateChanged;
                destination.PausedChanged -= OnStateChanged;
            }

            if (_locomotion != null)
                _locomotion.LocomotionController.IsAirborneChanged -= OnIsAirborneChanged;

            if (_restrictions != null)
                _restrictions.MovementRestrictions.DisabledChanged -= OnDisabledChanged;
        }

        void OnIsAirborneChanged(bool isAirborne) => OnStateChanged();

        void OnDisabledChanged(bool isDisabled) => OnStateChanged();

        void OnStateChanged()
        {
            if (_locomotion == null)
                return;

            // Turned off as a trip resumes, before Preparing enables the agent on the trip's next update.
            _locomotion.enabled = LocomotionShouldBeActive();
            RefreshAirbornePause();
        }

        bool LocomotionShouldBeActive() =>
            (_destination == null ||
             !_destination.DestinationController.IsActive ||
             _destination.DestinationController.IsPaused) &&
            (_restrictions == null || !_restrictions.MovementRestrictions.IsDisabled);

        // Taking or releasing the pause raises PausedChanged, which comes back here: the nested call only sets
        // whether Locomotion is on.
        void RefreshAirbornePause()
        {
            if (_destination == null || _isRefreshingAirbornePause)
                return;

            var isAirborne = _locomotion.enabled && _locomotion.LocomotionController.IsAirborne;

            if (isAirborne && _airbornePause == null)
            {
                _isRefreshingAirbornePause = true;
                _airbornePause = _destination.DestinationController.Pause();
                _isRefreshingAirbornePause = false;
            }
            else if (!isAirborne)
            {
                ReleaseAirbornePause();
            }
        }

        void ReleaseAirbornePause()
        {
            if (_airbornePause == null)
                return;

            var pause = _airbornePause;
            _airbornePause = null;

            _isRefreshingAirbornePause = true;
            pause.Release();
            _isRefreshingAirbornePause = false;
        }
    }
}
