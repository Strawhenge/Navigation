using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Facing
{
    // A point in world space for a character to face: fixed, a transform's position, or any moving point. Given to
    // LocomotionController.FacingTarget and DestinationController.FacingTarget (FacingScript sets both), which read
    // it every step, so a moving target needs no updates from outside. Made once; reading it allocates nothing.
    sealed class FacingTarget
    {
        // The default for DeadZone, in metres.
        public const float DefaultDeadZone = 0.5f;

        // Nothing to face: TryGetPosition and TryGetDirection are always false.
        public static FacingTarget None { get; } = new(() => null, null, false, 0f);

        readonly Func<Vector3?> _position;
        readonly Transform _transform;
        readonly bool _isTransform;

        FacingTarget(Func<Vector3?> position, Transform transform, bool isTransform, float deadZone)
        {
            _position = position;
            _transform = transform;
            _isTransform = isTransform;
            DeadZone = Mathf.Max(0f, deadZone);
        }

        // Closer than this (metres, measured flat), the target is ignored, so one standing on top of the character
        // doesn't spin it.
        public float DeadZone { get; }

        // A fixed point.
        public static FacingTarget Towards(Vector3 position, float deadZone = DefaultDeadZone) =>
            new(() => position, null, false, deadZone);

        // A transform's position. Once the transform is destroyed, there's no target.
        public static FacingTarget Towards(Transform transform, float deadZone = DefaultDeadZone)
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));

            return new FacingTarget(null, transform, true, deadZone);
        }

        // Any point, read every step. Null while there's no target (it has gone, say), as for a destroyed
        // transform. It mustn't allocate, or throw.
        public static FacingTarget Towards(Func<Vector3?> position, float deadZone = DefaultDeadZone)
        {
            if (position == null)
                throw new ArgumentNullException(nameof(position));

            return new FacingTarget(position, null, false, deadZone);
        }

        // False once a transform target has been destroyed, or while a moving point gives null.
        public bool TryGetPosition(out Vector3 position)
        {
            if (!_isTransform)
            {
                var current = _position();
                position = current ?? default;
                return current.HasValue;
            }

            if (_transform == null)
            {
                position = default;
                return false;
            }

            position = _transform.position;
            return true;
        }

        // The flat direction (unit length) from 'from' to the target, ignoring height. False with no target, or
        // within the dead zone.
        public bool TryGetDirection(Vector3 from, out Vector3 direction)
        {
            direction = default;

            if (!TryGetPosition(out var position))
                return false;

            var offset = position - from;
            offset.y = 0f;

            var distance = offset.magnitude;
            if (distance <= DeadZone || distance < 0.001f)
                return false;

            direction = offset / distance;
            return true;
        }
    }
}
