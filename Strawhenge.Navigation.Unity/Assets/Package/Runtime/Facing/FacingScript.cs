using System;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    // Sets where the character faces, on both LocomotionController and DestinationController at once, so the facing
    // carries over when one takes over from the other. Set it once when, say, a lock-on starts, and clear it when it
    // ends: the controllers read the target every step, so a moving target needs nothing more. See their
    // FacingTarget for how each uses it.
    //
    // Goes on the character's root, beside LocomotionScript and DestinationScript. Either can be missing. Its
    // inspector can set and clear targets in play mode.
    public sealed partial class FacingScript : MonoBehaviour
    {
        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("Closer than this (metres, measured flat), the target is ignored, so one standing on top of the " +
                 "character doesn't spin it.")]
        [SerializeField] float _deadZone = FacingTarget.DefaultDeadZone;

        // What the controllers are facing. Null for nothing.
        public FacingTarget Current { get; private set; }

        void Awake()
        {
            if (_locomotion == null)
                _locomotion = GetComponent<LocomotionScript>();

            if (_destination == null)
                _destination = GetComponent<DestinationScript>();
        }

        public void Set(Vector3 position) => Apply(FacingTarget.Towards(position, _deadZone));

        // Once the transform is destroyed, the controllers stop facing it.
        public void Set(Transform target)
        {
            if (target == null)
            {
                Clear();
                return;
            }

            Apply(FacingTarget.Towards(target, _deadZone));
        }

        // Read every step: it mustn't allocate, or throw.
        public void Set(Func<Vector3> position)
        {
            if (position == null)
            {
                Clear();
                return;
            }

            Apply(FacingTarget.Towards(position, _deadZone));
        }

        // Nothing is faced.
        public void Clear() => Apply(null);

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
