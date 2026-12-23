using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using System;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Facing
{
    // Sets where the character faces, on both LocomotionController and DestinationController at once, so the facing
    // carries over when one takes over from the other. Set it once when, say, a lock-on starts, and clear it when it
    // ends: the controllers read the target every step, so a moving target needs nothing more. See their
    // FacingTarget for how each uses it.
    //
    // Goes on the character's root or a child of it. Either LocomotionScript or DestinationScript can be missing; if
    // not set, they're looked for on this GameObject only (the character setup tool sets them). Its inspector can
    // set and clear targets in play mode.
    public sealed partial class FacingScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string LocomotionFieldName = nameof(_locomotion);
        internal const string DestinationFieldName = nameof(_destination);
        internal const string LoggerFieldName = nameof(_logger);

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("Closer than this (metres, measured flat), the target is ignored, so one standing on top of the " +
                 "character doesn't spin it.")]
        [SerializeField] float _deadZone = FacingTarget.DefaultDeadZone;

        // Optional: without one, errors go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        ILogger _unityLogger;

        // What the controllers are facing, for the inspector and tests. FacingTarget.None for nothing.
        internal FacingTarget Current { get; private set; } = FacingTarget.None;

        void Awake()
        {
            if (_locomotion == null)
                _locomotion = GetComponent<LocomotionScript>();

            if (_destination == null)
                _destination = GetComponent<DestinationScript>();
        }

        public void Set(Vector3 position) => Apply(FacingTarget.Towards(position, _deadZone));

        // Once the transform is destroyed, the controllers stop facing it. Null is an error: logged, and the target
        // is cleared.
        public void Set(Transform target)
        {
            if (target == null)
            {
                Logger.LogError($"{nameof(FacingScript)}.{nameof(Set)} was given a null transform - clearing the facing target.");
                Clear();
                return;
            }

            Apply(FacingTarget.Towards(target, _deadZone));
        }

        // Read every step: null while there's no target (it has gone, say), as for a destroyed transform. It mustn't
        // allocate, or throw. A null delegate is an error: logged, and the target is cleared.
        public void Set(Func<Vector3?> position)
        {
            if (position == null)
            {
                Logger.LogError($"{nameof(FacingScript)}.{nameof(Set)} was given a null delegate - clearing the facing target.");
                Clear();
                return;
            }

            Apply(FacingTarget.Towards(position, _deadZone));
        }

        // Nothing is faced.
        public void Clear() => Apply(FacingTarget.None);

        ILogger Logger => _loggerOverride ?? (_logger != null
            ? _logger.Logger
            : _unityLogger ??= new UnityLogger(gameObject));

        void Apply(FacingTarget target)
        {
            Current = target;

            if (_locomotion != null)
                _locomotion.LocomotionController.FacingTarget = target;

            if (_destination != null)
                _destination.DestinationController.FacingTarget = target;
        }
    }
}
