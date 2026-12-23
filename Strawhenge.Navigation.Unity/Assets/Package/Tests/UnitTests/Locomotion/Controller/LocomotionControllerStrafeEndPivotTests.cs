using NUnit.Framework;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Ending strafe while moving leaves the character facing away from where it travels (running backwards, say).
    // Turning round to face that way isn't a change of direction: no moving pivot plays, and the speed isn't limited
    // for a sharp turn. A real change of direction afterwards still pivots as usual.
    public class LocomotionControllerStrafeEndPivotTests
    {
        const int RunningPivotId = 2;
        const float SpeedTolerance = 0.01f;

        // Like the dev scene's Running 180.
        static readonly IPivotProfile RunningPivot = new FakePivotProfile(
            RunningPivotId,
            speedRange: new SerializedFloatRange(2f, float.PositiveInfinity),
            new SerializedFloatRange(-190f, -170f),
            new SerializedFloatRange(170f, 190f));

        [Test]
        public void Ending_strafe_while_running_backwards_requests_no_pivot()
        {
            var harness = CreateStrafingBackwards();
            var pivotRequested = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;

            harness.Controller.Strafe = false;
            harness.StepFor(1f);

            Assert.IsFalse(pivotRequested);
        }

        [Test]
        public void Ending_strafe_while_running_backwards_keeps_the_running_speed()
        {
            var harness = CreateStrafingBackwards();

            harness.Controller.Strafe = false;
            harness.Step();

            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void Ending_strafe_while_running_backwards_turns_to_face_the_way_it_runs()
        {
            var harness = CreateStrafingBackwards();

            harness.Controller.Strafe = false;
            harness.StepFor(1f);

            Assert.Less(Vector3.Angle(ForwardOf(harness), Vector3.back), 1f);
        }

        // Once facing the way it runs, reversing is a real change of direction.
        [Test]
        public void Reversing_after_turning_round_from_strafe_requests_the_running_pivot()
        {
            var harness = CreateStrafingBackwards();
            harness.Controller.Strafe = false;
            harness.StepFor(1f);

            int? pivotId = null;
            harness.Controller.PivotRequested += id => pivotId = id.Id;

            harness.Controller.Move(Vector3.forward);
            harness.Step();

            Assert.AreEqual(RunningPivotId, pivotId);
        }

        // Reversing as strafe ends turns the character to run the way it already faces: no turn, so no pivot.
        [Test]
        public void Ending_strafe_while_reversing_to_run_the_way_it_faces_requests_no_pivot()
        {
            var harness = CreateStrafingBackwards();
            var pivotRequested = false;
            harness.Controller.PivotRequested += _ => pivotRequested = true;

            harness.Controller.Strafe = false;
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1f);

            Assert.IsFalse(pivotRequested);
        }

        // Baseline: the pivot would match if strafe ending counted as a turn.
        [Test]
        public void Reversing_while_running_forwards_without_strafing_requests_the_running_pivot()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                MovingPivots = new[] { RunningPivot }
            });
            harness.Controller.Move(Vector3.forward);
            harness.StepFor(1.5f);

            int? pivotId = null;
            harness.Controller.PivotRequested += id => pivotId = id.Id;

            harness.Controller.Move(Vector3.back);
            harness.Step();

            Assert.AreEqual(RunningPivotId, pivotId);
        }

        static LocomotionControllerHarness CreateStrafingBackwards()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings
            {
                MovingPivots = new[] { RunningPivot }
            });

            harness.Controller.Strafe = true;
            harness.Controller.Move(Vector3.back);
            harness.StepFor(1.5f);

            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed, harness.LastRequestedSpeed, SpeedTolerance,
                "Setup failed: the character never got up to speed.");
            Assert.Less(Vector3.Angle(ForwardOf(harness), Vector3.forward), 1f,
                "Setup failed: the character should still face forwards while strafing.");

            return harness;
        }

        static Vector3 ForwardOf(LocomotionControllerHarness harness) => harness.Motor.Rotation * Vector3.forward;
    }
}
