using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.Gait;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The Strafing tree's forward-legs and backward-legs clips step in opposite directions, so they mustn't blend
    // for long: the legs change set past one angle from forward, and back below a smaller one.
    public class StrafeLegsTests
    {
        const float ToBackwardAngle = 120f;
        const float ToForwardAngle = 105f;
        const float BlendTime = 0.2f;
        const float DeltaTime = 0.02f;

        StrafeLegs _legs;

        [SetUp]
        public void SetUp() => _legs = new StrafeLegs();

        [Test]
        public void Starts_with_the_forward_legs()
        {
            Assert.IsFalse(_legs.IsBackward);
            Assert.AreEqual(0f, _legs.Blend);
        }

        [Test]
        public void Changes_to_the_backward_legs_past_the_backward_angle_on_the_right()
        {
            Step(angle: 125f);

            Assert.IsTrue(_legs.IsBackward);
        }

        [Test]
        public void Changes_to_the_backward_legs_past_the_backward_angle_on_the_left()
        {
            Step(angle: -125f);

            Assert.IsTrue(_legs.IsBackward);
        }

        [Test]
        public void Keeps_the_forward_legs_up_to_the_backward_angle()
        {
            Step(angle: 90f);
            Step(angle: 115f);

            Assert.IsFalse(_legs.IsBackward);
        }

        [Test]
        public void Keeps_the_backward_legs_between_the_angles()
        {
            Step(angle: 125f);
            Assume.That(_legs.IsBackward, "Setup failed: the legs should have changed to backward.");

            Step(angle: 110f);

            Assert.IsTrue(_legs.IsBackward);
        }

        [Test]
        public void Changes_back_to_the_forward_legs_below_the_forward_angle()
        {
            Step(angle: 125f);
            Assume.That(_legs.IsBackward, "Setup failed: the legs should have changed to backward.");

            Step(angle: 100f);

            Assert.IsFalse(_legs.IsBackward);
        }

        [Test]
        public void Changes_straight_from_backward_to_forward_across_the_middle()
        {
            Step(angle: 180f);
            Assume.That(_legs.IsBackward, "Setup failed: the legs should have changed to backward.");

            Step(angle: 0f);

            Assert.IsFalse(_legs.IsBackward);
        }

        // The direction means nothing while standing still.
        [Test]
        public void Keeps_the_legs_while_the_gait_is_too_short()
        {
            Step(angle: 125f);
            Assume.That(_legs.IsBackward, "Setup failed: the legs should have changed to backward.");

            Step(angle: 0f, length: StrafeLegs.MinimumGait * 0.5f);

            Assert.IsTrue(_legs.IsBackward);
        }

        // Without the smaller angle counting as the backward one, every direction between them would change the legs
        // back and forth each update.
        [Test]
        public void A_forward_angle_above_the_backward_angle_counts_as_the_backward_angle()
        {
            Step(angle: 110f, toBackwardAngle: 100f, toForwardAngle: 130f);
            Assume.That(_legs.IsBackward, "Setup failed: the legs should have changed to backward.");

            Step(angle: 110f, toBackwardAngle: 100f, toForwardAngle: 130f);

            Assert.IsTrue(_legs.IsBackward);
        }

        [Test]
        public void Cross_fades_to_the_backward_legs_over_the_blend_time()
        {
            for (var time = 0f; time < BlendTime * 0.5f - DeltaTime * 0.5f; time += DeltaTime)
                Step(angle: 180f);

            Assert.AreEqual(0.5f, _legs.Blend, 0.01f, "Halfway through the blend time.");

            for (var time = 0f; time < BlendTime * 0.5f; time += DeltaTime)
                Step(angle: 180f);

            Assert.AreEqual(1f, _legs.Blend, 0.0001f, "After the blend time.");
        }

        [Test]
        public void Cross_fades_back_to_the_forward_legs()
        {
            Step(angle: 180f, snap: true);
            Assume.That(_legs.Blend, Is.EqualTo(1f), "Setup failed: the legs should be backward.");

            Step(angle: 0f);

            Assert.That(_legs.Blend, Is.LessThan(1f).And.GreaterThan(0f));
        }

        [Test]
        public void Snaps_to_the_legs_when_asked()
        {
            Step(angle: 180f, snap: true);

            Assert.AreEqual(1f, _legs.Blend);
        }

        [Test]
        public void Snaps_to_the_legs_without_a_blend_time()
        {
            _legs.Update(Gait(180f, 1f), ToBackwardAngle, ToForwardAngle, 0f, DeltaTime, snap: false);

            Assert.AreEqual(1f, _legs.Blend);
        }

        void Step(
            float angle,
            float length = 1f,
            float toBackwardAngle = ToBackwardAngle,
            float toForwardAngle = ToForwardAngle,
            bool snap = false) =>
            _legs.Update(Gait(angle, length), toBackwardAngle, toForwardAngle, BlendTime, DeltaTime, snap);

        // angle: degrees from forward, clockwise (right positive).
        static Vector2 Gait(float angle, float length)
        {
            var radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * length;
        }
    }
}
