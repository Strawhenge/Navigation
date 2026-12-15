using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource.Velocity
{
    // A movement source that only reports a velocity, for whatever moves the character without pivots, jumps, falls
    // or landings (being dragged, placed at a point), so MovementAnimationSyncScript follows it while it's active.
    // Turned on and off with Activate / Deactivate; IsActiveChanged is raised only when that changes. Reads zero
    // velocity, and not strafing, while inactive. The Animator replies (TriggerJump, CompletePivot, CompleteLanding)
    // do nothing, as it never asks for any.
    //
    // MovementSourceManagerScript uses the first active source, so put one for something that holds Locomotion
    // (which stays active while held) before the Locomotion source.
    sealed class VelocityMovementSource : IMovementSource
    {
        readonly Func<Vector3> _getVelocity;
        readonly Func<bool> _getIsStrafing;

        public VelocityMovementSource(Func<Vector3> getVelocity)
            : this(getVelocity, () => false)
        {
        }

        // Both are read whenever the velocity and strafing are, while active: they mustn't allocate or throw.
        public VelocityMovementSource(Func<Vector3> getVelocity, Func<bool> getIsStrafing)
        {
            _getVelocity = getVelocity;
            _getIsStrafing = getIsStrafing;
        }

        public event Action<FootVariantId> JumpTriggerRequested
        {
            add { }
            remove { }
        }

        public event Action JumpBegan
        {
            add { }
            remove { }
        }

        public event Action JumpEnded
        {
            add { }
            remove { }
        }

        public event Action<FootVariantId> PivotRequested
        {
            add { }
            remove { }
        }

        public event Action FallBegan
        {
            add { }
            remove { }
        }

        public event Action FallEnded
        {
            add { }
            remove { }
        }

        public event Action<int> LandingRequested
        {
            add { }
            remove { }
        }

        public event Action PivotCancelled
        {
            add { }
            remove { }
        }

        public event Action LandingCancelled
        {
            add { }
            remove { }
        }

        public event Action JumpTriggerCancelled
        {
            add { }
            remove { }
        }

        public event Action<bool> IsActiveChanged;

        public Vector3 CurrentVelocity => IsActive ? _getVelocity() : Vector3.zero;

        public bool IsActive { get; private set; }

        public bool IsStrafing => IsActive && _getIsStrafing();

        public void Activate() => SetActive(true);

        public void Deactivate() => SetActive(false);

        public void TriggerJump()
        {
        }

        public void CompletePivot()
        {
        }

        public void CompleteLanding()
        {
        }

        void SetActive(bool isActive)
        {
            if (IsActive == isActive)
                return;

            IsActive = isActive;
            IsActiveChanged?.Invoke(isActive);
        }
    }
}