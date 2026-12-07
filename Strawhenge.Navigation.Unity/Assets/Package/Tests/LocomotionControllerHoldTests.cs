using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity.Tests
{
    // LocomotionController.Hold, on a FakeMotor: while held, something else moves the character and locomotion
    // leaves it alone. These hold without gravity, where locomotion doesn't move the character at all.
    public class LocomotionControllerHoldTests
    {
        const int PivotId = 3;
        const int JumpId = 5;
        const int LandingId = 7;
        const float AngleTolerance = 1f;

        static readonly SerializedFloatRange Any = new(float.NegativeInfinity, float.PositiveInfinity);

        [Test]
        public void Held_character_is_not_moved_by_input()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);
            Assert.Greater(harness.Motor.Position.z, 0.1f, "Setup failed: the character never moved.");

            harness.Controller.Hold(useGravity: false);
            var heldAt = harness.Motor.Position;
            var moves = harness.Motor.Moves.Count;
            harness.StepFor(0.5f);

            Assert.AreEqual(heldAt, harness.Motor.Position, "The held character moved.");
            Assert.AreEqual(moves, harness.Motor.Moves.Count, "Locomotion moved the held character.");
        }

        [Test]
        public void Held_character_is_not_turned_by_input()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Hold(useGravity: false);

            harness.Controller.Move(Vector3.right);
            harness.StepFor(0.5f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance);
        }

        [Test]
        public void Held_character_does_not_face_its_target()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.FacingTarget = FacingTarget.Towards(new Vector3(10f, 0f, 0f));
            harness.Controller.Hold(useGravity: false);

            harness.StepFor(0.5f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance);
        }

        [Test]
        public void Held_character_cannot_jump()
        {
            var harness = new LocomotionControllerHarness();
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Step();
            harness.Controller.Hold(useGravity: false);

            harness.Controller.Jump();
            harness.StepFor(0.5f);

            Assert.IsFalse(jumpBegan);
        }

        [Test]
        public void Velocity_reads_zero_while_held()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);
            Assert.Greater(harness.Controller.CurrentVelocity.magnitude, 1f, "Setup failed: the character never got moving.");

            harness.Controller.Hold(useGravity: false);
            harness.Step();

            Assert.AreEqual(Vector3.zero, harness.Controller.CurrentVelocity);
        }

        [Test]
        public void Hold_cancels_a_pivot()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                MovingPivots = new IPivotProfile[]
                {
                    new FakePivotProfile(
                        PivotId,
                        speedRange: new SerializedFloatRange(3f, 10f),
                        new SerializedFloatRange(150f, 180f),
                        new SerializedFloatRange(-180f, -150f))
                }
            });
            var pivotRequested = false;
            var pivotCancelled = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;
            harness.Controller.PivotCancelled += () => pivotCancelled = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);
            harness.Controller.Move(Vector3.back);
            harness.Step();
            Assert.IsTrue(pivotRequested, "Setup failed: no pivot was requested.");

            harness.Controller.Hold(useGravity: false);

            Assert.IsTrue(pivotCancelled);
        }

        [Test]
        public void Hold_cancels_a_jump_wind_up()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                Jumps = new IJumpProfile[] { new FakeJumpProfile(JumpId, Any) }
            });
            var triggerRequested = false;
            var triggerCancelled = false;
            harness.Controller.JumpTriggerRequested += _ => triggerRequested = true;
            harness.Controller.JumpTriggerCancelled += () => triggerCancelled = true;
            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(triggerRequested, "Setup failed: no wind-up was requested.");

            harness.Controller.Hold(useGravity: false);

            Assert.IsTrue(triggerCancelled);
        }

        [Test]
        public void Hold_cancels_a_landing()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                FallDistance = 1f,
                FallLandings = new ILandingProfile[] { new FakeLandingProfile(LandingId, Any, Any) }
            });
            var landingRequested = false;
            var landingCancelled = false;
            harness.Controller.LandingRequested += _ => landingRequested = true;
            harness.Controller.LandingCancelled += () => landingCancelled = true;
            harness.Motor.GroundHeight = -3f;
            Assert.IsTrue(harness.StepUntil(() => landingRequested), "Setup failed: no landing was requested.");

            harness.Controller.Hold(useGravity: false);

            Assert.IsTrue(landingCancelled);
        }

        [Test]
        public void Hold_without_gravity_ends_a_jump()
        {
            var harness = new LocomotionControllerHarness();
            var jumpEnded = 0;
            harness.Controller.JumpEnded += () => jumpEnded++;
            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(harness.StepUntil(() => harness.Controller.IsAirborne), "Setup failed: the jump never began.");

            harness.Controller.Hold(useGravity: false);

            Assert.AreEqual(1, jumpEnded, "The jump should end once.");
            Assert.IsFalse(harness.Controller.IsAirborne);
        }

        [Test]
        public void Stays_held_until_every_hold_is_released()
        {
            var harness = new LocomotionControllerHarness();
            var first = harness.Controller.Hold(useGravity: false);
            var second = harness.Controller.Hold(useGravity: false);

            first.Release();
            first.Release();
            Assert.IsTrue(harness.Controller.IsHeld, "The other hold is still held.");

            second.Release();
            Assert.IsFalse(harness.Controller.IsHeld);
        }

        [Test]
        public void Held_changed_is_raised_only_when_the_held_state_changes()
        {
            var harness = new LocomotionControllerHarness();
            var changes = new List<bool>();
            harness.Controller.HeldChanged += changes.Add;

            var first = harness.Controller.Hold(useGravity: false);
            var second = harness.Controller.Hold();
            first.Release();
            second.Release();

            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        [Test]
        public void Carries_on_after_the_last_hold_is_released()
        {
            var harness = new LocomotionControllerHarness();
            var hold = harness.Controller.Hold(useGravity: false);
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);

            hold.Release();
            harness.StepFor(0.5f);

            Assert.Greater(harness.Motor.Position.z, 0.1f, "The character should move again once released.");
        }

        // Baseline for the test below: the same drop is a fall when the character is moved without a hold.
        [Test]
        public void Moved_down_into_the_air_without_a_hold_is_a_fall()
        {
            Assert.IsTrue(MovedDownWhileHeldThenReleased(hold: false), "Setup failed: the drop isn't a fall.");
        }

        // Whatever moved the character while held took it there: falls count from where it's released.
        [Test]
        public void Moved_down_into_the_air_while_held_counts_the_fall_from_the_release()
        {
            Assert.IsFalse(MovedDownWhileHeldThenReleased(hold: true),
                "Only the 1 m drop after the release should count, short of FallDistance.");
        }

        [Test]
        public void Hold_taken_while_off_is_still_held_once_turned_on()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Deactivate();

            harness.Controller.Hold(useGravity: false);
            harness.Controller.Activate();
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);

            Assert.IsTrue(harness.Controller.IsHeld);
            Assert.AreEqual(Vector3.zero, harness.Motor.Position, "The held character moved.");
        }

        // From the ground at 10 m, moved down to 5 m in the air above ground at 4 m, then released (or, without a
        // hold, just moved there). FallDistance is 2 m: counted from 10 m it's a fall, from 5 m it isn't.
        static bool MovedDownWhileHeldThenReleased(bool hold)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { FallDistance = 2f });
            var fallBegan = false;
            harness.Controller.FallBegan += () => fallBegan = true;
            harness.Motor.GroundHeight = 10f;
            harness.Motor.Position = new Vector3(0f, 10f, 0f);
            harness.Step();
            Assert.IsTrue(harness.Motor.IsGrounded, "Setup failed: the character isn't on the ground at 10 m.");

            var held = hold ? harness.Controller.Hold(useGravity: false) : null;
            harness.Motor.GroundHeight = 4f;
            harness.Motor.Position = new Vector3(0f, 5f, 0f);
            harness.Step();
            held?.Release();

            Assert.IsTrue(harness.StepUntil(() => harness.Motor.IsGrounded), "Setup failed: never reached the ground.");
            harness.Step();

            return fallBegan;
        }
    }
}
