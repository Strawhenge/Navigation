using NUnit.Framework;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Strafing has its own walk and run speeds, for strafe animations that move at a different speed from the
    // forward ones, and falls back to the walk and run speeds when they aren't set (0).
    public class LocomotionControllerStrafeSpeedTests
    {
        const float SpeedTolerance = 0.01f;
        const float StrafeWalkSpeed = 1.9f;
        const float StrafeRunSpeed = 3.8f;

        [Test]
        public void Strafing_runs_at_strafe_run_speed()
        {
            var harness = CreateWithStrafeSpeeds();

            harness.Controller.Strafe = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(StrafeRunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void Strafing_walks_at_strafe_walk_speed()
        {
            var harness = CreateWithStrafeSpeeds();

            harness.Controller.Strafe = true;
            harness.Controller.Walk = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(StrafeWalkSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void Sprinting_while_strafing_runs_at_strafe_run_speed()
        {
            var harness = CreateWithStrafeSpeeds();

            harness.Controller.Strafe = true;
            harness.Controller.Sprint = true;
            harness.Controller.Walk = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(StrafeRunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        // Baseline for the tests above: the strafe speeds only apply while strafing.
        [Test]
        public void Running_without_strafing_ignores_the_strafe_speeds()
        {
            var harness = CreateWithStrafeSpeeds();

            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void Strafing_runs_at_run_speed_without_a_strafe_run_speed()
        {
            var harness = new LocomotionControllerHarness();

            harness.Controller.Strafe = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void Strafing_walks_at_walk_speed_without_a_strafe_walk_speed()
        {
            var harness = new LocomotionControllerHarness();

            harness.Controller.Strafe = true;
            harness.Controller.Walk = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.AreEqual(DefaultLocomotionSettings.WalkSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        static LocomotionControllerHarness CreateWithStrafeSpeeds() =>
            new(new FakeLocomotionSettings
            {
                StrafeWalkSpeed = StrafeWalkSpeed,
                StrafeRunSpeed = StrafeRunSpeed
            });
    }
}
