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
    // Goes on the character's root, beside LocomotionScript and DestinationScript. Either can be missing.
    public sealed partial class FacingScript : MonoBehaviour
    {
        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("Faced while nothing is set from code. Can be changed in play mode.")]
        [SerializeField] Transform _target;

        [Tooltip("Closer than this (metres, measured flat), the target is ignored, so one standing on top of the " +
                 "character doesn't spin it.")]
        [SerializeField] float _deadZone = FacingTarget.DefaultDeadZone;

        bool _isAwake;
        bool _isSetFromCode;

        // What the controllers are facing. Null for nothing.
        public FacingTarget Current { get; private set; }

        void Awake()
        {
            if (_locomotion == null)
                _locomotion = GetComponent<LocomotionScript>();

            if (_destination == null)
                _destination = GetComponent<DestinationScript>();

            _isAwake = true;
            ApplyInspectorTarget();
        }

        // The inspector's target (or dead zone) changed in play mode.
        void OnValidate()
        {
            if (_isAwake && !_isSetFromCode)
                ApplyInspectorTarget();
        }

        public void Set(Vector3 position) => SetFromCode(FacingTarget.Towards(position, _deadZone));

        // Once the transform is destroyed, the controllers stop facing it.
        public void Set(Transform target)
        {
            if (target == null)
            {
                Clear();
                return;
            }

            SetFromCode(FacingTarget.Towards(target, _deadZone));
        }

        // Read every step: it mustn't allocate, or throw.
        public void Set(Func<Vector3> position)
        {
            if (position == null)
            {
                Clear();
                return;
            }

            SetFromCode(FacingTarget.Towards(position, _deadZone));
        }

        // Goes back to the inspector's target, if there is one; otherwise nothing is faced.
        public void Clear()
        {
            _isSetFromCode = false;
            ApplyInspectorTarget();
        }

        void SetFromCode(FacingTarget target)
        {
            _isSetFromCode = true;
            Apply(target);
        }

        void ApplyInspectorTarget() =>
            Apply(_target != null ? FacingTarget.Towards(_target, _deadZone) : null);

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
