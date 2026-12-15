using Strawhenge.Navigation.Unity.MovementSource.Velocity;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    // A VelocityMovementSourceScript driven by hand: a settable velocity and strafing, and Begin / End in place
    // of the events a real one activates and deactivates from.
    class FakeVelocityMovementSourceScript : VelocityMovementSourceScript
    {
        public Vector3 CurrentVelocity { get; set; }

        public bool Strafe { get; set; }

        protected override Vector3 Velocity => CurrentVelocity;

        protected override bool IsStrafing => Strafe;

        public void Begin() => Activate();

        public void End() => Deactivate();
    }
}