using NUnit.Framework;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // LocomotionController.FacingTarget, on a FakeMotor. The character starts at the origin facing +z.
    public class LocomotionControllerFacingTests
    {
        const int StationaryPivotId = 4;
        const float AngleTolerance = 1f;

        // 90 degrees to the character's right.
        static readonly Vector3 ToTheRight = new(10f, 0f, 0f);

        [Test]
        public void Strafing_turns_to_face_the_target_while_standing()
        {
            var harness = WithTarget(ToTheRight);
            harness.Controller.Strafe = true;

            harness.StepFor(0.5f);

            Assert.Less(AngleTo(harness, ToTheRight), AngleTolerance);
        }

        [Test]
        public void Strafing_faces_the_target_while_moving()
        {
            var harness = WithTarget(ToTheRight);
            harness.Controller.Strafe = true;

            harness.Controller.Move(Vector3.forward);
            harness.StepFor(0.5f);

            Assert.Greater(harness.Motor.Position.z, 0.5f, "Setup failed: the character never moved.");
            Assert.Less(AngleTo(harness, ToTheRight), 2f);
        }

        [Test]
#pragma warning disable AccessToModifiedClosure // The test changes the captured value on purpose.
        public void Strafing_follows_a_moving_target()
        {
            var target = ToTheRight;
            var harness = new LocomotionControllerHarness();
            harness.Controller.FacingTarget = FacingTarget.Towards(() => target);
            harness.Controller.Strafe = true;
            harness.StepFor(0.5f);
            Assert.Less(AngleTo(harness, target), AngleTolerance,
                "Setup failed: the character never faced the target.");

            target = new Vector3(-10f, 0f, 0f);
            harness.StepFor(1f);

            Assert.Less(AngleTo(harness, target), AngleTolerance);
        }
#pragma warning restore AccessToModifiedClosure

        // Baseline for the strafing tests above: with no target, strafing holds the facing.
        [Test]
        public void Strafing_without_a_target_keeps_its_facing()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.Strafe = true;

            harness.Controller.Move(Vector3.right);
            harness.StepFor(0.5f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance);
        }

        [Test]
        public void Moving_without_strafing_ignores_the_target()
        {
            var harness = WithTarget(ToTheRight);

            harness.Controller.Move(Vector3.back);
            harness.StepFor(1f);

            Assert.Less(Quaternion.Angle(Quaternion.LookRotation(Vector3.back), harness.Motor.Rotation),
                AngleTolerance);
        }

        [Test]
        public void Standing_turns_to_face_a_target_past_the_start_angle()
        {
            var harness = WithTarget(ToTheRight);

            harness.StepFor(1f);

            Assert.LessOrEqual(AngleTo(harness, ToTheRight),
                DefaultLocomotionSettings.FacingTurnStopAngle + AngleTolerance);
        }

        [Test]
        public void Standing_does_not_turn_for_a_target_within_the_start_angle()
        {
            var within = Quaternion.Euler(0f, 20f, 0f) * new Vector3(0f, 0f, 10f);
            var harness = WithTarget(within);

            harness.StepFor(1f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance,
                "A target 20 degrees off, within the 30 degree start angle, shouldn't turn the character.");
        }

        // With a stop angle of 20 degrees, the turn ends between 14 and 20 degrees short (the last step turns 6),
        // rather than carrying on to face the target exactly.
        [Test]
        public void Standing_turn_stops_within_the_stop_angle()
        {
            var harness = WithTarget(ToTheRight, new FakeLocomotionSettings { FacingTurnStopAngle = 20f });

            harness.StepFor(1f);
            var stoppedAt = harness.Motor.Rotation;
            harness.StepFor(0.5f);

            var angle = AngleTo(harness, ToTheRight);
            Assert.LessOrEqual(angle, 20f + AngleTolerance, "The turn should reach the stop angle.");
            Assert.Greater(angle, 10f, "The turn should stop at the stop angle, not carry on.");
            Assert.Less(Quaternion.Angle(stoppedAt, harness.Motor.Rotation), AngleTolerance,
                "The character kept turning.");
        }

        [Test]
        public void Standing_turn_waits_for_the_delay()
        {
            var harness = WithTarget(ToTheRight, new FakeLocomotionSettings { FacingTurnDelay = 0.5f });

            harness.StepFor(0.3f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance,
                "The character turned before the delay.");

            harness.StepFor(1f);
            Assert.LessOrEqual(AngleTo(harness, ToTheRight),
                DefaultLocomotionSettings.FacingTurnStopAngle + AngleTolerance,
                "The character should turn once the delay has passed.");
        }

        // No tap-or-hold decision: there's no input, so the pivot is requested on the first step.
        [Test]
        public void Standing_turn_plays_a_stationary_pivot_that_matches()
        {
            var harness = WithTarget(ToTheRight, new FakeLocomotionSettings
            {
                StationaryPivots = new IPivotProfile[]
                {
                    new FakePivotProfile(
                        StationaryPivotId,
                        speedRange: new SerializedFloatRange(0f, 0.5f),
                        new SerializedFloatRange(60f, 120f))
                }
            });
            int? pivotId = null;
            harness.Controller.PivotRequested += id => pivotId = id.Id;

            harness.Step();

            Assert.AreEqual(StationaryPivotId, pivotId);
        }

        // A pivot that didn't turn the character (no animation played it) isn't requested again: the turn carries
        // on without it.
        [Test]
        public void Standing_turn_carries_on_after_a_pivot_that_did_not_turn()
        {
            var harness = WithTarget(ToTheRight, new FakeLocomotionSettings
            {
                StationaryPivots = new IPivotProfile[]
                {
                    new FakePivotProfile(
                        StationaryPivotId,
                        speedRange: new SerializedFloatRange(0f, 0.5f),
                        new SerializedFloatRange(60f, 120f))
                }
            });
            var pivotRequests = 0;
            harness.Controller.PivotRequested += _ => pivotRequests++;
            harness.Step();
            Assert.AreEqual(1, pivotRequests, "Setup failed: no pivot was requested.");

            harness.Controller.CompletePivot();
            harness.StepFor(1f);

            Assert.AreEqual(1, pivotRequests, "The pivot was requested again.");
            Assert.LessOrEqual(AngleTo(harness, ToTheRight),
                DefaultLocomotionSettings.FacingTurnStopAngle + AngleTolerance);
        }

        [Test]
        public void Input_takes_over_a_standing_turn()
        {
            var harness = WithTarget(ToTheRight);
            harness.Step(3);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance,
                "Setup failed: the standing turn never began.");

            harness.Controller.Move(Vector3.back);
            harness.StepFor(1f);

            Assert.Less(Quaternion.Angle(Quaternion.LookRotation(Vector3.back), harness.Motor.Rotation),
                AngleTolerance);
        }

        [Test]
        public void No_standing_turn_while_airborne()
        {
            var harness = new LocomotionControllerHarness();
            var jumpEnded = false;
            harness.Controller.JumpEnded += () => jumpEnded = true;
            harness.Step();
            harness.Controller.Jump();
            harness.Step(2);
            Assert.Greater(harness.Motor.Position.y, 0f, "Setup failed: the jump never left the ground.");

            harness.Controller.FacingTarget = FacingTarget.Towards(ToTheRight);
            Assert.IsTrue(harness.StepUntil(() => jumpEnded), "Setup failed: the jump never landed.");

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance,
                "The character turned to the target in the air.");
        }

        [Test]
        public void Standing_ignores_a_target_within_the_dead_zone()
        {
            var harness = new LocomotionControllerHarness();
            harness.Controller.FacingTarget = FacingTarget.Towards(new Vector3(0.3f, 0f, 0f), deadZone: 0.5f);

            harness.StepFor(1f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, harness.Motor.Rotation), AngleTolerance);
        }

        static LocomotionControllerHarness WithTarget(Vector3 target, ILocomotionSettings settings = null)
        {
            var harness = new LocomotionControllerHarness(settings);
            harness.Controller.FacingTarget = FacingTarget.Towards(target);
            return harness;
        }

        // How far (degrees, flat) the character's facing is from the target.
        static float AngleTo(LocomotionControllerHarness harness, Vector3 target)
        {
            var toTarget = target - harness.Motor.Position;
            toTarget.y = 0f;
            return Vector3.Angle(harness.Motor.Rotation * Vector3.forward, toTarget);
        }
    }
}