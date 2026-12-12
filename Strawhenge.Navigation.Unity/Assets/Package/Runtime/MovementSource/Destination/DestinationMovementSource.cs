using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource.Destination
{
    // Active while a trip is in progress and not paused: while paused something else (Locomotion, say) moves the
    // character, so MovementSourceManagerScript picks that, and the animation sync follows it.
    class DestinationMovementSource : IMovementSource
    {
        readonly DestinationController _destinationController;
        bool _isActive;

        public DestinationMovementSource(DestinationController destinationController)
        {
            _destinationController = destinationController;
            _isActive = IsActive;

            _destinationController.Activated += RefreshIsActive;
            _destinationController.Deactivated += RefreshIsActive;
            _destinationController.PausedChanged += RefreshIsActive;
        }

        public event Action<FootVariantId> JumpTriggerRequested
        {
            add => _destinationController.JumpTriggerRequested += value;
            remove => _destinationController.JumpTriggerRequested -= value;
        }

        public event Action JumpBegan
        {
            add => _destinationController.JumpBegan += value;
            remove => _destinationController.JumpBegan -= value;
        }

        public event Action JumpEnded
        {
            add => _destinationController.JumpEnded += value;
            remove => _destinationController.JumpEnded -= value;
        }

        public event Action<FootVariantId> PivotRequested
        {
            add => _destinationController.PivotRequested += value;
            remove => _destinationController.PivotRequested -= value;
        }

        public event Action FallBegan
        {
            add => _destinationController.FallBegan += value;
            remove => _destinationController.FallBegan -= value;
        }

        public event Action FallEnded
        {
            add => _destinationController.FallEnded += value;
            remove => _destinationController.FallEnded -= value;
        }

        public event Action<int> LandingRequested
        {
            add => _destinationController.LandingRequested += value;
            remove => _destinationController.LandingRequested -= value;
        }

        public event Action PivotCancelled
        {
            add => _destinationController.PivotCancelled += value;
            remove => _destinationController.PivotCancelled -= value;
        }

        public event Action LandingCancelled
        {
            add => _destinationController.LandingCancelled += value;
            remove => _destinationController.LandingCancelled -= value;
        }

        public event Action JumpTriggerCancelled
        {
            add => _destinationController.JumpTriggerCancelled += value;
            remove => _destinationController.JumpTriggerCancelled -= value;
        }

        // Raised only when IsActive changes: a trip starting or ending, or being paused or resumed.
        public event Action<bool> IsActiveChanged;

        public Vector3 CurrentVelocity => _destinationController.CurrentVelocity;

        public bool IsActive => _destinationController.IsActive && !_destinationController.IsPaused;

        public bool IsStrafing => _destinationController.IsStrafing;

        public void TriggerJump()
        {
            _destinationController.TriggerJump();
        }

        public void CompletePivot()
        {
            _destinationController.CompletePivot();
        }

        public void CompleteLanding()
        {
            _destinationController.CompleteLanding();
        }

        void RefreshIsActive()
        {
            var isActive = IsActive;

            if (isActive == _isActive)
                return;

            _isActive = isActive;
            IsActiveChanged?.Invoke(isActive);
        }
    }
}