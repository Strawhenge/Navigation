using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Tests.Fakes;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Speeds map to the blend trees' fixed gaits through the clips' own speeds, so any set of clips covers the ground at
    // the speed the character moves.
    public class GaitMappingTests
    {
        const float Tolerance = 0.0001f;

        // Round numbers: the slowest walk is 0.5 m/s.
        static readonly FakeAnimationClipsSettings Clips = new()
        {
            WalkSpeed = 1f,
            MinimumWalkPlaybackSpeed = 0.5f,
            RunSpeed = 3f,
            SprintSpeed = 6f,
            StrafeWalkSpeed = 2f,
            StrafeRunSpeed = 4f
        };

        [TestCase(0f, GaitMapping.Idle)]
        [TestCase(0.5f, GaitMapping.SlowestWalk)]
        [TestCase(1f, GaitMapping.Walk)]
        [TestCase(3f, GaitMapping.Run)]
        [TestCase(6f, GaitMapping.Sprint)]
        public void Locomotion_gait_is_the_tree_threshold_at_each_clip_speed(float speed, float gait)
        {
            Assert.AreEqual(gait, GaitMapping.LocomotionGait(speed, Clips), Tolerance);
        }

        [TestCase(0.25f, 0.25f)]
        [TestCase(0.75f, 0.75f)]
        [TestCase(2f, 1.5f)]
        [TestCase(4.5f, 2.5f)]
        public void Locomotion_gait_is_in_proportion_between_clip_speeds(float speed, float gait)
        {
            Assert.AreEqual(gait, GaitMapping.LocomotionGait(speed, Clips), Tolerance);
        }

        [Test]
        public void Locomotion_gait_is_held_at_sprint_above_the_sprint_clip_speed()
        {
            Assert.AreEqual(GaitMapping.Sprint, GaitMapping.LocomotionGait(9f, Clips), Tolerance);
        }

        [TestCase(0.25f, 0.5f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.75f, 0.75f)]
        public void Walk_plays_slower_below_walk_speed_down_to_its_minimum(float speed, float animationSpeed)
        {
            Assert.AreEqual(animationSpeed, GaitMapping.LocomotionAnimationSpeed(speed, Clips), Tolerance);
        }

        [TestCase(1f)]
        [TestCase(3f)]
        [TestCase(6f)]
        public void Locomotion_plays_at_its_normal_rate_from_walk_to_sprint_speed(float speed)
        {
            Assert.AreEqual(1f, GaitMapping.LocomotionAnimationSpeed(speed, Clips), Tolerance);
        }

        // So the feet keep pace rather than slide.
        [Test]
        public void Sprint_plays_faster_above_the_sprint_clip_speed()
        {
            Assert.AreEqual(1.5f, GaitMapping.LocomotionAnimationSpeed(9f, Clips), Tolerance);
        }

        [TestCase(0f, GaitMapping.Idle)]
        [TestCase(1f, 0.5f)]
        [TestCase(2f, GaitMapping.Walk)]
        [TestCase(3f, 1.5f)]
        [TestCase(4f, GaitMapping.Run)]
        [TestCase(6f, GaitMapping.Run)]
        public void Strafe_gait_follows_the_strafe_clip_speeds(float speed, float gait)
        {
            Assert.AreEqual(gait, GaitMapping.StrafeGait(speed, Clips), Tolerance);
        }

        [TestCase(2f, 1f)]
        [TestCase(4f, 1f)]
        [TestCase(6f, 1.5f)]
        public void Strafe_run_plays_faster_above_the_strafe_run_clip_speed(float speed, float animationSpeed)
        {
            Assert.AreEqual(animationSpeed, GaitMapping.StrafeAnimationSpeed(speed, Clips), Tolerance);
        }
    }
}
