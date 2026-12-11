using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource
{
    public sealed class NullMovementSource : IMovementSource
    {
        public static NullMovementSource Instance { get; } = new();

        NullMovementSource()
        {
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

        public event Action<bool> IsActiveChanged
        {
            add { }
            remove { }
        }

        public Vector3 CurrentVelocity => Vector3.zero;

        public bool IsActive => false;

        public bool IsStrafing => false;

        public void TriggerJump()
        {
        }

        public void CompletePivot()
        {
        }

        public void CompleteLanding()
        {
        }
    }
}