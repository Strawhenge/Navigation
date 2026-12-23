using NUnit.Framework;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // LocomotionController.Warp, on a FakeMotor: the character is put somewhere else straight away, and whatever it
    // was doing ends.
    public class LocomotionControllerWarpTests
    {
        const int PivotId = 3;
        const int JumpId = 5;
        const int LandingId = 7;
        const float AngleTolerance = 1f;

        static readonly SerializedFloatRange Any = new(float.NegativeInfinity, float.PositiveInfinity);

        static readonly Vector3 Elsewhere = new(10f, 0f, 20f);

        [Test]
        public void Warp_moves_the_character_and_faces_the_given_rotation()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            var rotation = Quaternion.Euler(0f, 90f, 0f);

            harness.Controller.Warp(Elsewhere, rotation);

            Assert.AreEqual(1, harness.Motor.WarpCount, "The motor should have been warped.");
            Assert.AreEqual(Elsewhere, harness.Motor.Position);
            Assert.Less(Quaternion.Angle(rotation, harness.Motor.Rotation), AngleTolerance);
        }

        // With no input, the character keeps facing the given rotation rather than turning back to the old one.
        [Test]
        public void Warped_character_keeps_facing_the_given_rotation()
        {
            var harness = new LocomotionControllerHarness();
            harness.Step();
            var rotation = Quaternion.Euler(0f, 90f, 0f);

            harness.Controller.Warp(Elsewhere, rotation);
            harness.StepFor(0.5f);

            Assert.Less(Quaternion.Angle(rotation, harness.Motor.Rotation), AngleTolerance);
        }

        // Afterwards too: the controller turns towards its target facing, which the warp takes from the character.
        [Test]
        public void Warp_without_a_rotation_keeps_the_facing()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Move(Vector3.right);
            harness.StepFor(1f);
            harness.Controller.Move(Vector3.zero);
            var rotation = harness.Motor.Rotation;
            Assert.Greater(Quaternion.Angle(Quaternion.identity, rotation), 45f,
                "Setup failed: the character never turned away from its starting facing.");

            harness.Controller.Warp(Elsewhere);
            Assert.Less(Quaternion.Angle(rotation, harness.Motor.Rotation), AngleTolerance, "The warp changed the facing.");

            harness.StepFor(0.5f);
            Assert.Less(Quaternion.Angle(rotation, harness.Motor.Rotation), AngleTolerance,
                "The character turned away after the warp.");
        }

        [Test]
        public void Warp_drops_the_speed()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);
            Assert.Greater(harness.LastRequestedSpeed, 3f, "Setup failed: the character never got up to speed.");

            harness.Controller.Warp(Elsewhere);
            harness.Step();

            Assert.Less(harness.LastRequestedSpeed, 1f, "The character should start again from still.");
        }

        [Test]
        public void Warp_while_inactive_still_moves_the_character()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Deactivate();

            harness.Controller.Warp(Elsewhere);

            Assert.AreEqual(Elsewhere, harness.Motor.Position);
        }

        // Baseline for the test below: the jump would otherwise be followed by its landing.
        [Test]
        public void Jump_lands_with_a_matching_landing()
        {
            var harness = JumpAndLeaveTheGround(out var landingRequested, out _);

            Assert.IsTrue(harness.StepUntil(() => landingRequested()), "The jump should have landed.");
        }

        [Test]
        public void Warp_mid_jump_ends_the_jump_without_a_landing()
        {
            var harness = JumpAndLeaveTheGround(out var landingRequested, out var jumpEndedCount);

            harness.Controller.Warp(Elsewhere);
            Assert.AreEqual(1, jumpEndedCount(), "The jump should have ended once.");

            harness.StepFor(1f);

            Assert.IsFalse(landingRequested(), "A warp isn't a landing.");
            Assert.AreEqual(1, jumpEndedCount(), "The jump ended again after the warp.");
        }

        // Fall_ends_and_a_landing_is_requested_when_a_profile_matches (LocomotionControllerFallTests) is the
        // baseline: the fall would otherwise end with its landing.
        [Test]
        public void Warp_mid_fall_ends_the_fall_without_a_landing()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                FallDistance = 1f,
                FallLandings = new ILandingProfile[] { new FakeLandingProfile(LandingId, Any, Any) }
            });
            var fallBegan = false;
            var fallEndedCount = 0;
            var landingRequested = false;
            harness.Controller.FallBegan += () => fallBegan = true;
            harness.Controller.FallEnded += () => fallEndedCount++;
            harness.Controller.LandingRequested += _ => landingRequested = true;

            harness.Motor.GroundHeight = -100f;
            Assert.IsTrue(harness.StepUntil(() => fallBegan), "Setup failed: the fall never began.");

            harness.Motor.GroundHeight = 0f;
            harness.Controller.Warp(Elsewhere);
            Assert.AreEqual(1, fallEndedCount, "The fall should have ended once.");

            harness.StepFor(1f);

            Assert.IsFalse(landingRequested, "A warp isn't a landing.");
            Assert.AreEqual(1, fallEndedCount, "The fall ended again after the warp.");
        }

        [Test]
        public void Warp_mid_pivot_cancels_it_and_frees_the_character()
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

            harness.Controller.Warp(Elsewhere);

            Assert.IsTrue(pivotCancelled, "The pivot should have been cancelled.");

            harness.StepFor(0.5f);
            Assert.Less(harness.Motor.Position.z, Elsewhere.z - 0.1f, "The character should move again after the warp.");
        }

        [Test]
        public void Warp_mid_wind_up_cancels_the_jump()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                Jumps = new IJumpProfile[] { new FakeJumpProfile(JumpId, Any) }
            });
            var triggerRequested = false;
            var triggerCancelled = false;
            var jumpBegan = false;
            harness.Controller.JumpTriggerRequested += _ => triggerRequested = true;
            harness.Controller.JumpTriggerCancelled += () => triggerCancelled = true;
            harness.Controller.JumpBegan += () => jumpBegan = true;

            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(triggerRequested, "Setup failed: no wind-up was requested.");

            harness.Controller.Warp(Elsewhere);
            Assert.IsTrue(triggerCancelled, "The wind-up should have been cancelled.");

            harness.Controller.TriggerJump();
            harness.StepFor(0.5f);
            Assert.IsFalse(jumpBegan, "A cancelled wind-up shouldn't launch the jump.");
        }

        [Test]
        public void Warp_mid_landing_cancels_it_and_frees_the_character()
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

            harness.Motor.GroundHeight = 0f;
            harness.Controller.Warp(Elsewhere);
            Assert.IsTrue(landingCancelled, "The landing should have been cancelled.");

            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);
            Assert.Greater(harness.Motor.Position.z, Elsewhere.z + 0.1f, "The character should move again after the warp.");
        }

        // Baseline for the test below: moving the character without telling the controller makes the drop from
        // the ground it stood on a fall.
        [Test]
        public void Moving_the_motor_down_into_the_air_without_a_warp_is_a_fall()
        {
            var fallBegan = DropIntoTheAir(warp: false);

            Assert.IsTrue(fallBegan, "Setup failed: the drop isn't seen as a fall.");
        }

        [Test]
        public void Warping_down_into_the_air_counts_the_fall_from_the_new_height()
        {
            var fallBegan = DropIntoTheAir(warp: true);

            Assert.IsFalse(fallBegan, "Only the 1 m drop after the warp should count, short of FallDistance.");
        }

        // Baseline for the test below: moved into the air without a warp, the character still has coyote time.
        [Test]
        public void Moving_the_motor_into_the_air_without_a_warp_leaves_coyote_time()
        {
            var jumpBegan = JumpAfterGoingIntoTheAir(warp: false);

            Assert.IsTrue(jumpBegan, "Setup failed: the jump should begin within coyote time.");
        }

        [Test]
        public void No_coyote_time_after_warping_into_the_air()
        {
            var jumpBegan = JumpAfterGoingIntoTheAir(warp: true);

            Assert.IsFalse(jumpBegan, "A character warped into the air shouldn't be able to jump.");
        }

        static bool JumpAfterGoingIntoTheAir(bool warp)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { CoyoteTime = 0.2f });
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Step();
            Assert.IsTrue(harness.Motor.IsGrounded, "Setup failed: the character isn't on the ground.");

            harness.Motor.GroundHeight = null;
            var high = new Vector3(0f, 10f, 0f);

            if (warp)
                harness.Controller.Warp(high);
            else
                harness.Motor.Position = high;

            harness.Controller.Jump();
            harness.Step();

            return jumpBegan;
        }

        // From the ground at 10 m, down to 5 m in the air above ground at 4 m. FallDistance is 2 m: a fall counted
        // from 10 m begins at once, one counted from 5 m never does.
        static bool DropIntoTheAir(bool warp)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { FallDistance = 2f });
            var fallBegan = false;
            harness.Controller.FallBegan += () => fallBegan = true;

            harness.Motor.GroundHeight = 10f;
            harness.Motor.Position = new Vector3(0f, 10f, 0f);
            harness.Step();
            Assert.IsTrue(harness.Motor.IsGrounded, "Setup failed: the character isn't on the ground at 10 m.");

            harness.Motor.GroundHeight = 4f;
            var lower = new Vector3(0f, 5f, 0f);

            if (warp)
                harness.Controller.Warp(lower);
            else
                harness.Motor.Position = lower;

            Assert.IsTrue(harness.StepUntil(() => harness.Motor.IsGrounded), "Setup failed: never reached the ground.");
            harness.Step();

            return fallBegan;
        }

        // Jumps with a landing that matches any jump, and steps until the character is in the air.
        static LocomotionControllerHarness JumpAndLeaveTheGround(
            out System.Func<bool> landingRequested,
            out System.Func<int> jumpEndedCount)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                JumpLandings = new ILandingProfile[] { new FakeLandingProfile(LandingId, Any, Any) }
            });
            var requested = false;
            var ended = 0;
            harness.Controller.LandingRequested += _ => requested = true;
            harness.Controller.JumpEnded += () => ended++;
            landingRequested = () => requested;
            jumpEndedCount = () => ended;

            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(harness.StepUntil(() => harness.Motor.Position.y > 0.2f), "Setup failed: the jump never left the ground.");

            return harness;
        }
    }
}
