using NUnit.Framework;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Maneuvers disabled (MovementRestrictions.DisableManeuvers, e.g. while grappling), on a FakeMotor: no pivots,
    // jumps or landings, but the character otherwise moves as usual. The cases that end maneuvers being disabled
    // are the baselines: the same settings and input do pivot, jump and land.
    public class LocomotionControllerManeuversTests
    {
        const int PivotId = 3;
        const int JumpId = 4;
        const int LandingId = 7;

        static readonly SerializedFloatRange Any = new(float.NegativeInfinity, float.PositiveInfinity);
        static readonly SerializedFloatRange TurnRight = new(90f, 180f);
        static readonly SerializedFloatRange TurnLeft = new(-180f, -90f);

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Moving_pivot(bool disabled, bool expectPivot)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { MovingPivots = Pivots() });
            var pivotRequested = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            harness.Controller.SetManeuversDisabled(disabled);
            harness.Controller.Move(Vector3.back);
            harness.StepFor(1f);

            Assert.AreEqual(expectPivot, pivotRequested);

            if (disabled)
                AssertFacing(harness, Vector3.back);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Stationary_pivot(bool disabled, bool expectPivot)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { StationaryPivots = Pivots() });
            var pivotRequested = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;
            harness.Step();

            harness.Controller.SetManeuversDisabled(disabled);
            harness.Controller.Move(Vector3.back);
            harness.Step();
            harness.Controller.Move(Vector3.zero);
            harness.StepFor(1f);

            Assert.AreEqual(expectPivot, pivotRequested);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Pivot_to_a_facing_target(bool disabled, bool expectPivot)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { StationaryPivots = Pivots() });
            var pivotRequested = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;
            harness.Step();

            harness.Controller.SetManeuversDisabled(disabled);
            harness.Controller.FacingTarget = FacingTarget.Towards(new Vector3(0f, 0f, -10f));
            harness.StepFor(2f);

            Assert.AreEqual(expectPivot, pivotRequested);

            if (disabled)
                Assert.Less(Vector3.Angle(harness.Motor.Rotation * Vector3.forward, Vector3.back), 10f,
                    "The character should still turn to face the target.");
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Jump(bool disabled, bool expectJump)
        {
            var harness = new LocomotionControllerHarness();
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Step();

            harness.Controller.SetManeuversDisabled(disabled);
            harness.Controller.Jump();
            harness.StepFor(0.5f);

            Assert.AreEqual(expectJump, jumpBegan);
        }

        [Test]
        public void A_jump_asked_for_while_disabled_is_not_made_once_enabled()
        {
            var harness = new LocomotionControllerHarness();
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Step();
            harness.Controller.SetManeuversDisabled(true);
            harness.Controller.Jump();

            harness.Controller.SetManeuversDisabled(false);
            harness.StepFor(0.5f);

            Assert.IsFalse(jumpBegan);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Fall_landing(bool disabled, bool expectLanding)
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                FallDistance = 1f,
                FallLandings = Landings()
            });
            var landingRequested = false;
            var fallEnded = false;
            harness.Controller.LandingRequested += _ => landingRequested = true;
            harness.Controller.FallEnded += () => fallEnded = true;
            harness.Step();

            harness.Controller.SetManeuversDisabled(disabled);
            harness.Motor.GroundHeight = -3f;
            Assert.IsTrue(harness.StepUntil(() => fallEnded), "The character should still fall and land.");
            harness.Step();

            Assert.AreEqual(expectLanding, landingRequested);
        }

        [Test]
        public void A_jump_in_the_air_finishes_without_a_landing()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { JumpLandings = Landings() });
            var landingRequested = false;
            var jumpEnded = 0;
            harness.Controller.LandingRequested += _ => landingRequested = true;
            harness.Controller.JumpEnded += () => jumpEnded++;
            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(harness.StepUntil(() => harness.Controller.IsAirborne), "Setup failed: the jump never began.");

            harness.Controller.SetManeuversDisabled(true);

            Assert.IsTrue(harness.Controller.IsAirborne, "The jump should carry on.");
            Assert.IsTrue(harness.StepUntil(() => jumpEnded > 0), "The jump should end on the ground.");
            harness.Step();
            Assert.IsFalse(landingRequested);
        }

        [Test]
        public void Moves_at_the_usual_speed()
        {
            var settings = new FakeLocomotionSettings();
            var harness = new LocomotionControllerHarness(settings);
            harness.Controller.SetManeuversDisabled(true);

            harness.Controller.Move(Vector3.forward);
            harness.StepFor(3f);

            Assert.AreEqual(settings.RunSpeed, harness.LastRequestedSpeed, 0.01f);
        }

        [Test]
        public void Disabling_cancels_a_pivot_and_the_character_moves_on()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { MovingPivots = Pivots() });
            var pivotRequested = false;
            var pivotCancelled = 0;
            harness.Controller.PivotRequested += _ => pivotRequested = true;
            harness.Controller.PivotCancelled += () => pivotCancelled++;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);
            harness.Controller.Move(Vector3.back);
            harness.Step();
            Assert.IsTrue(pivotRequested, "Setup failed: no pivot was requested.");

            harness.Controller.SetManeuversDisabled(true);
            var moves = harness.Motor.Moves.Count;
            harness.Step();

            Assert.AreEqual(1, pivotCancelled);
            Assert.Greater(harness.Motor.Moves.Count, moves, "The character should move again straight away.");
        }

        [Test]
        public void Disabling_cancels_a_landing()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                FallDistance = 1f,
                FallLandings = Landings()
            });
            var landingRequested = false;
            var landingCancelled = 0;
            harness.Controller.LandingRequested += _ => landingRequested = true;
            harness.Controller.LandingCancelled += () => landingCancelled++;
            harness.Motor.GroundHeight = -3f;
            Assert.IsTrue(harness.StepUntil(() => landingRequested), "Setup failed: no landing was requested.");

            harness.Controller.SetManeuversDisabled(true);

            Assert.AreEqual(1, landingCancelled);
        }

        [Test]
        public void Disabling_cancels_a_jump_wind_up()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                Jumps = new IJumpProfile[] { new FakeJumpProfile(JumpId, Any) }
            });
            var jumpTriggerRequested = false;
            var jumpTriggerCancelled = 0;
            var jumpBegan = false;
            harness.Controller.JumpTriggerRequested += _ => jumpTriggerRequested = true;
            harness.Controller.JumpTriggerCancelled += () => jumpTriggerCancelled++;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Step();
            harness.Controller.Jump();
            Assert.IsTrue(jumpTriggerRequested, "Setup failed: no wind-up was requested.");

            harness.Controller.SetManeuversDisabled(true);
            harness.Controller.TriggerJump();
            harness.Step();

            Assert.AreEqual(1, jumpTriggerCancelled);
            Assert.IsFalse(jumpBegan, "A late trigger shouldn't launch the cancelled jump.");
        }

        // Let go of mid-turn: the rest of the turn is still big enough for the pivot, but it's finished normally.
        [Test]
        public void Enabling_part_way_through_a_turn_does_not_pivot()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { MovingPivots = Pivots() });
            var pivotCount = 0;
            harness.Controller.PivotRequested += _ => pivotCount++;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);
            harness.Controller.SetManeuversDisabled(true);
            harness.Controller.Move(Vector3.back);
            harness.Step();
            Assert.Greater(Vector3.Angle(harness.Motor.Rotation * Vector3.forward, Vector3.back), 90f,
                "Setup failed: the character has already turned out of the pivot's range.");

            harness.Controller.SetManeuversDisabled(false);
            harness.StepFor(1f);

            Assert.AreEqual(0, pivotCount, "The turn should finish without a pivot.");
            AssertFacing(harness, Vector3.back);

            harness.Controller.Move(Vector3.forward);
            harness.Step();

            Assert.AreEqual(1, pivotCount, "The next turn should pivot again.");
        }

        [Test]
        public void Stays_disabled_when_turned_off_and_on()
        {
            var harness = new LocomotionControllerHarness();
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Controller.SetManeuversDisabled(true);

            harness.Controller.Deactivate();
            harness.Controller.Activate();
            harness.Step();
            harness.Controller.Jump();
            harness.StepFor(0.5f);

            Assert.IsFalse(jumpBegan);
        }

        static IPivotProfile[] Pivots() =>
            new IPivotProfile[] { new FakePivotProfile(PivotId, Any, TurnRight, TurnLeft) };

        static ILandingProfile[] Landings() =>
            new ILandingProfile[] { new FakeLandingProfile(LandingId, Any, Any) };

        static void AssertFacing(LocomotionControllerHarness harness, Vector3 direction) =>
            Assert.Less(Vector3.Angle(harness.Motor.Rotation * Vector3.forward, direction), 1f,
                "The character should have turned normally.");
    }
}
