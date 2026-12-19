using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination.DestinationArgs
{
    // Where a request goes: a fixed location, a transform, or any moving point. A moving one is read every update
    // while the agent is moving, so nothing outside has to keep the trip up to date. A struct, so a request to a
    // fixed location allocates nothing more for it.
    readonly struct DestinationTarget
    {
        readonly Vector3 _location;
        readonly Transform _transform;
        readonly Func<Vector3?> _position;
        readonly bool _isTransform;

        DestinationTarget(Vector3 location, Transform transform, Func<Vector3?> position)
        {
            _location = location;
            _transform = transform;
            _position = position;

            // Kept, as a destroyed transform equals null.
            _isTransform = transform != null;
        }

        public bool IsMoving => _isTransform || _position != null;

        public static DestinationTarget At(Vector3 location) => new(location, null, null);

        public static DestinationTarget At(Transform transform)
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));

            return new DestinationTarget(default, transform, null);
        }

        // Null while there's no target, as for a destroyed transform. It mustn't allocate, or throw.
        public static DestinationTarget At(Func<Vector3?> position)
        {
            if (position == null)
                throw new ArgumentNullException(nameof(position));

            return new DestinationTarget(default, null, position);
        }

        // False once the transform has been destroyed, or while the moving point gives null.
        public bool TryGetLocation(out Vector3 location)
        {
            location = _location;

            if (_isTransform)
            {
                if (_transform == null)
                    return false;

                location = _transform.position;
                return true;
            }

            if (_position == null)
                return true;

            var current = _position();
            location = current ?? default;
            return current.HasValue;
        }
    }
}
