using NUnit.Framework;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests
{
    // LocomotionController.IsGrounded, on a FakeMotor: the motor's own grounded status, passed through.
    public class LocomotionControllerGroundedTests
    {
        [Test]
        public void Is_true_on_the_ground()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();

            Assert.IsTrue(harness.Controller.IsGrounded);
        }

        [Test]
        public void Is_false_as_soon_as_the_character_leaves_the_ground_before_it_counts_as_airborne()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            Assert.IsTrue(harness.Controller.IsGrounded, "Setup failed: the character should start on the ground.");

            harness.Motor.GroundHeight = -100f;
            harness.Step();

            Assert.IsFalse(harness.Controller.IsAirborne, "Setup failed: one step off a ledge shouldn't be airborne yet.");
            Assert.IsFalse(harness.Controller.IsGrounded, "It should be off the ground straight away.");
        }

        [Test]
        public void Follows_the_motor_while_held_without_gravity()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            harness.Controller.Hold(useGravity: false);

            // As a held action's root motion would: up, then back down onto the ground.
            harness.Motor.Position = new Vector3(0, 1, 0);
            harness.Step();
            Assert.IsFalse(harness.Controller.IsGrounded, "It should be off the ground while lifted.");

            harness.Motor.Position = Vector3.zero;
            harness.Step();
            Assert.IsTrue(harness.Controller.IsGrounded, "It should be grounded once back down.");
        }

        [Test]
        public void Is_false_landing_off_a_ledge_while_held_without_gravity()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            harness.Controller.Hold(useGravity: false);

            harness.Motor.GroundHeight = null;
            harness.Step();

            Assert.IsFalse(
                harness.Controller.IsAirborne,
                "Setup failed: held without gravity, the character doesn't fall, so it isn't airborne.");
            Assert.IsFalse(harness.Controller.IsGrounded, "There's no ground under it.");
        }

        [Test]
        public void Is_false_while_locomotion_is_off()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            Assert.IsTrue(harness.Controller.IsGrounded, "Setup failed: the character should start on the ground.");

            harness.Controller.Deactivate();

            Assert.IsFalse(harness.Controller.IsGrounded);
        }
    }
}
