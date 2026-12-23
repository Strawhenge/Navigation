using NUnit.Framework;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // A stick pushed part of the way: the character moves at that fraction of the selected speed, and pivots and
    // jumps are matched on the speed it's really moving at.
    public class LocomotionControllerAnalogTests
    {
        const float HalfStick = 0.5f;
        const float HalfRunSpeed = DefaultLocomotionSettings.RunSpeed * HalfStick;
        const float SpeedTolerance = 0.01f;

        const int JoggingPivotId = 1;
        const int RunningPivotId = 2;
        const int StandingJumpId = 3;
        const int RunningJumpId = 4;

        static readonly IPivotProfile JoggingPivot = new FakePivotProfile(
            JoggingPivotId,
            speedRange: new SerializedFloatRange(1.5f, 3f),
            new SerializedFloatRange(150f, 180f),
            new SerializedFloatRange(-180f, -150f));

        static readonly IPivotProfile RunningPivot = new FakePivotProfile(
            RunningPivotId,
            speedRange: new SerializedFloatRange(3f, float.PositiveInfinity),
            new SerializedFloatRange(150f, 180f),
            new SerializedFloatRange(-180f, -150f));

        static readonly IJumpProfile RunningJump = new FakeJumpProfile(RunningJumpId, new SerializedFloatRange(3f, 10f));

        static readonly IJumpProfile StandingJump = new FakeJumpProfile(StandingJumpId, new SerializedFloatRange(0f, 3f));

        [Test]
        public void Half_a_stick_moves_at_half_the_speed()
        {
            var harness = RunForward(HalfStick);

            Assert.AreEqual(HalfRunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        // Baseline for the half-stick reversal.
        [Test]
        public void Running_pivot_is_requested_when_reversing_with_the_stick_all_the_way()
        {
            var harness = RunForward(1f);
            int? pivotId = null;
            harness.Controller.PivotRequested += id => pivotId = id.Id;

            harness.Controller.Move(Vector3.back);
            harness.Step();

            Assert.AreEqual(RunningPivotId, pivotId);
        }

        [Test]
        public void Pivot_for_the_speed_moved_at_is_requested_when_reversing_with_half_a_stick()
        {
            var harness = RunForward(HalfStick);
            int? pivotId = null;
            harness.Controller.PivotRequested += id => pivotId = id.Id;

            harness.Controller.Move(Vector3.back * HalfStick);
            harness.Step();

            Assert.AreEqual(JoggingPivotId, pivotId);
        }

        // Baseline for the half-stick jump.
        [Test]
        public void Running_jump_is_requested_with_the_stick_all_the_way()
        {
            var harness = RunForward(1f);
            int? jumpId = null;
            harness.Controller.JumpTriggerRequested += id => jumpId = id.Id;

            harness.Controller.Jump();

            Assert.AreEqual(RunningJumpId, jumpId);
        }

        [Test]
        public void Jump_for_the_speed_moved_at_is_requested_with_half_a_stick()
        {
            var harness = RunForward(HalfStick);
            int? jumpId = null;
            harness.Controller.JumpTriggerRequested += id => jumpId = id.Id;

            harness.Controller.Jump();

            Assert.AreEqual(StandingJumpId, jumpId);
        }

        // Steered in the air towards the same half speed, not half of it again.
        [Test]
        public void Keeps_half_the_speed_in_the_air_with_half_a_stick()
        {
            var harness = RunForward(HalfStick, withJumps: false);
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;

            harness.Controller.Jump();
            harness.StepFor(0.2f);
            Assert.IsTrue(jumpBegan, "Setup failed: the character didn't jump.");
            Assert.IsFalse(harness.Motor.IsGrounded, "Setup failed: the character has already landed.");

            Assert.AreEqual(HalfRunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        // Releasing a stick passes through smaller inputs on its way to the centre. Keeping momentum, those don't
        // slow the character: only no input holds the speed, and a smaller input the same way mustn't take it away.
        [Test]
        public void Keeps_the_speed_in_the_air_while_releasing_the_stick_when_keeping_momentum()
        {
            var harness = RunForward(1f, withJumps: false, AirborneMovement.ControlledKeepsMomentum);
            var jumpBegan = false;
            harness.Controller.JumpBegan += () => jumpBegan = true;
            harness.Controller.Jump();
            harness.Step();
            Assert.IsTrue(jumpBegan, "Setup failed: the character didn't jump.");

            foreach (var stick in new[] { 0.8f, 0.6f, 0.4f, 0.2f, 0f })
            {
                harness.Controller.Move(Vector3.forward * stick);
                harness.Step();
            }

            Assert.IsFalse(harness.Motor.IsGrounded, "Setup failed: the character has already landed.");
            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        // Baseline: steering against the movement still slows it.
        [Test]
        public void Slows_in_the_air_when_steering_back_when_keeping_momentum()
        {
            var harness = RunForward(1f, withJumps: false, AirborneMovement.ControlledKeepsMomentum);
            harness.Controller.Jump();
            harness.Step();

            harness.Controller.Move(Vector3.back);
            harness.StepFor(0.1f);

            Assert.IsFalse(harness.Motor.IsGrounded, "Setup failed: the character has already landed.");
            Assert.Less(harness.LastRequestedSpeed, DefaultLocomotionSettings.RunSpeed - 1f);
        }

        // Baseline for the tests below.
        [Test]
        public void A_small_stick_moves_slowly_with_no_minimum_move_speed()
        {
            var harness = new LocomotionControllerHarness();

            harness.Controller.Move(Vector3.forward * 0.15f);
            harness.StepFor(1f);

            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed * 0.15f, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void A_small_stick_moves_at_the_minimum_move_speed()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { MinimumMoveSpeed = 1f });

            harness.Controller.Move(Vector3.forward * 0.15f); // 0.75 m/s at run speed.
            harness.StepFor(1f);

            Assert.AreEqual(1f, harness.LastRequestedSpeed, SpeedTolerance);
        }

        [Test]
        public void The_minimum_move_speed_is_never_more_than_the_selected_speed()
        {
            var harness = new LocomotionControllerHarness(new FakeLocomotionSettings { MinimumMoveSpeed = 3f });
            harness.Controller.Walk = true;

            harness.Controller.Move(Vector3.forward * 0.15f);
            harness.StepFor(1f);

            Assert.AreEqual(DefaultLocomotionSettings.WalkSpeed, harness.LastRequestedSpeed, SpeedTolerance);
        }

        static LocomotionControllerHarness RunForward(
            float stick,
            bool withJumps = true,
            AirborneMovement airborneMovement = DefaultLocomotionSettings.AirborneMovement)
        {
            var settings = new FakeLocomotionSettings
            {
                MovingPivots = new[] { RunningPivot, JoggingPivot },
                AirborneMovement = airborneMovement
            };

            if (withJumps)
                settings.Jumps = new[] { RunningJump, StandingJump };

            var harness = new LocomotionControllerHarness(settings);

            harness.Controller.Move(Vector3.forward * stick);
            harness.StepFor(1f);
            Assert.AreEqual(DefaultLocomotionSettings.RunSpeed * stick, harness.LastRequestedSpeed, SpeedTolerance,
                "Setup failed: the character never got up to speed.");

            return harness;
        }
    }
}
