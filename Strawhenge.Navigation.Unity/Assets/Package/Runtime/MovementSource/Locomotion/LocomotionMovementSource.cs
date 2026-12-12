using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource.Locomotion
{
    class LocomotionMovementSource : IMovementSource
    {
        readonly LocomotionController _locomotion;

        public LocomotionMovementSource(LocomotionController locomotion)
        {
            _locomotion = locomotion;
        }
        
        public event Action<FootVariantId> JumpTriggerRequested
        {
            add => _locomotion.JumpTriggerRequested += value;
            remove => _locomotion.JumpTriggerRequested -= value;
        }

        public event Action JumpBegan
        {
            add => _locomotion.JumpBegan += value;
            remove => _locomotion.JumpBegan -= value;
        }

        public event Action JumpEnded
        {
            add => _locomotion.JumpEnded += value;
            remove => _locomotion.JumpEnded -= value;
        }

        public event Action<FootVariantId> PivotRequested
        {
            add => _locomotion.PivotRequested += value;
            remove => _locomotion.PivotRequested -= value;
        }

        public event Action FallBegan
        {
            add => _locomotion.FallBegan += value;
            remove => _locomotion.FallBegan -= value;
        }

        public event Action FallEnded
        {
            add => _locomotion.FallEnded += value;
            remove => _locomotion.FallEnded -= value;
        }

        public event Action<int> LandingRequested
        {
            add => _locomotion.LandingRequested += value;
            remove => _locomotion.LandingRequested -= value;
        }

        // A pivot that carried the character off the ground, or a warp. LocomotionController completes pivots that
        // time out, and clears its own waits when it's deactivated, which also changes the active movement source.
        public event Action PivotCancelled
        {
            add => _locomotion.PivotCancelled += value;
            remove => _locomotion.PivotCancelled -= value;
        }

        // Only for a warp: LocomotionController completes landings that time out (see PivotCancelled).
        public event Action LandingCancelled
        {
            add => _locomotion.LandingCancelled += value;
            remove => _locomotion.LandingCancelled -= value;
        }

        // A jump wind-up that timed out (unlike pivots and landings, the jump is cancelled, not completed), or a
        // warp.
        public event Action JumpTriggerCancelled
        {
            add => _locomotion.JumpTriggerCancelled += value;
            remove => _locomotion.JumpTriggerCancelled -= value;
        }

        public event Action<bool> IsActiveChanged
        {
            add => _locomotion.IsActiveChanged += value;
            remove => _locomotion.IsActiveChanged -= value;
        }

        public Vector3 CurrentVelocity => _locomotion.CurrentVelocity;
       
        public bool IsActive => _locomotion.IsActive;
      
        public bool IsStrafing => _locomotion.Strafe;
        
        public void TriggerJump()
        {
            _locomotion.TriggerJump();
        }

        public void CompletePivot()
        {
            _locomotion.CompletePivot();
        }

        public void CompleteLanding()
        {
            _locomotion.CompleteLanding();
        }
    }
}