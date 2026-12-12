using NUnit.Framework;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests
{
    // LocomotionController.CurrentFallDistance, on a FakeMotor: how far the character has dropped, for a
    // consumer's own reactions to long falls.
    public class LocomotionControllerFallDistanceTests
    {
        const float Tolerance = 0.05f;

        [Test]
        public void Is_zero_while_grounded()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);
            Assert.IsTrue(harness.Motor.IsGrounded, "Setup failed: the character isn't on the ground.");

            Assert.AreEqual(0f, harness.Controller.CurrentFallDistance);
        }

        [Test]
        public void Grows_while_falling_off_a_ledge()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();

            harness.Motor.GroundHeight = -100f;
            Assert.IsTrue(harness.StepUntil(() => harness.Motor.Position.y < -3f), "Setup failed: the character never fell.");

            // Worked out at the start of each step, before that step's move.
            var heightBeforeStep = harness.Motor.Position.y;
            harness.Step();

            Assert.AreEqual(-heightBeforeStep, harness.Controller.CurrentFallDistance, Tolerance);
        }

        [Test]
        public void Stays_zero_through_a_jump_on_flat_ground()
        {
            var harness = new LocomotionControllerHarness();
            var jumpBegan = false;
            var jumpEnded = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Controller.JumpEnded += () => jumpEnded = true;
            harness.Step();

            harness.Controller.Jump();
            var largest = 0f;
            Assert.IsTrue(harness.StepUntil(() =>
            {
                largest = Mathf.Max(largest, harness.Controller.CurrentFallDistance);
                return jumpEnded;
            }), "Setup failed: the jump never ended.");

            Assert.IsTrue(jumpBegan, "Setup failed: the jump never began.");
            Assert.AreEqual(0f, largest, Tolerance, "A jump that lands where it took off isn't a drop.");
        }

        [Test]
        public void Counts_from_take_off_when_jumping_down_onto_lower_ground()
        {
            var harness = new LocomotionControllerHarness();
            var jumpEnded = false;
            harness.Controller.JumpEnded += () => jumpEnded = true;
            harness.Step();

            harness.Controller.Jump();
            harness.Step();
            harness.Motor.GroundHeight = -5f;

            var largest = 0f;
            Assert.IsTrue(harness.StepUntil(() =>
            {
                largest = Mathf.Max(largest, harness.Controller.CurrentFallDistance);
                return jumpEnded;
            }), "Setup failed: the jump never landed.");

            // The last step read before the landing is a frame above the ground, at most.
            Assert.AreEqual(5f, largest, 0.5f, "The drop should count from the take-off height.");
        }

        [Test]
        public void Is_back_to_zero_after_landing()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();

            harness.Motor.GroundHeight = -5f;
            Assert.IsTrue(harness.StepUntil(() => harness.Controller.CurrentFallDistance > 1f),
                "Setup failed: the character never fell.");
            Assert.IsTrue(harness.StepUntil(() => harness.Motor.IsGrounded), "Setup failed: the character never landed.");
            harness.Step();

            Assert.AreEqual(0f, harness.Controller.CurrentFallDistance);
        }

        [Test]
        public void Is_zero_while_locomotion_is_off()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            harness.Motor.GroundHeight = -100f;
            Assert.IsTrue(harness.StepUntil(() => harness.Controller.CurrentFallDistance > 1f),
                "Setup failed: the character never fell.");

            harness.Controller.Deactivate();

            Assert.AreEqual(0f, harness.Controller.CurrentFallDistance);
        }

        // Something else moved the character while locomotion was off: the drop counts from where it is when it's
        // turned on again.
        [Test]
        public void Starts_from_zero_when_locomotion_is_turned_on_again()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            harness.Controller.Deactivate();

            harness.Motor.GroundHeight = -100f;
            harness.Motor.Position = new Vector3(0f, -50f, 0f);
            harness.Controller.Activate();

            Assert.AreEqual(0f, harness.Controller.CurrentFallDistance);
        }
    }
}
