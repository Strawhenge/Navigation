using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.UpperBodyStabilizer;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests
{
    public class PelvisSwingFilterTests
    {
        const float SmoothingTime = 0.5f;
        const float DeltaTime = 0.02f;

        // A run's: one stride, and how far the pelvis swings to each side of its lean.
        const float StrideTime = 0.7f;
        const float SwingAngle = 10f;

        static readonly Quaternion Lean = Quaternion.Euler(15f, 0f, 0f);

        PelvisSwingFilter _filter;

        [SetUp]
        public void SetUp() => _filter = new PelvisSwingFilter();

        [Test]
        public void Corrects_nothing_to_start_with()
        {
            var correction = Step(Lean);

            AssertRotation(Quaternion.identity, correction, 0.1f);
        }

        [Test]
        public void Takes_a_sudden_swing_back_to_where_the_pelvis_was()
        {
            Step(Lean);

            var swung = Quaternion.Euler(0f, 0f, SwingAngle) * Lean;
            var correction = Step(swung);

            AssertRotation(Lean, correction * swung, 1f);
        }

        [Test]
        public void Steadies_a_run_but_keeps_its_lean()
        {
            var largestAngle = 0f;

            for (var time = 0f; time < StrideTime * 10f; time += DeltaTime)
            {
                var swing = SwingAngle * Mathf.Sin(time / StrideTime * 2f * Mathf.PI);
                var pelvis = Quaternion.Euler(0f, 0f, swing) * Lean;
                var steadied = Step(pelvis) * pelvis;

                // Once the average has settled.
                if (time > StrideTime * 5f)
                    largestAngle = Mathf.Max(largestAngle, Quaternion.Angle(Lean, steadied));
            }

            Assert.Less(largestAngle, SwingAngle * 0.35f, "Most of the swing should be gone, leaving the lean.");
        }

        [Test]
        public void Follows_a_change_of_lean()
        {
            Step(Quaternion.identity);

            var correction = Quaternion.identity;
            for (var time = 0f; time < SmoothingTime * 8f; time += DeltaTime)
                correction = Step(Lean);

            AssertRotation(Quaternion.identity, correction, 0.5f);
        }

        [Test]
        public void Starts_again_after_a_reset()
        {
            Step(Quaternion.identity);
            _filter.Reset();

            var correction = Step(Lean);

            AssertRotation(Quaternion.identity, correction, 0.1f);
        }

        [Test]
        public void Corrects_nothing_without_a_smoothing_time()
        {
            _filter.Update(Quaternion.identity, smoothingTime: 0f, DeltaTime);

            var correction = _filter.Update(Lean, smoothingTime: 0f, DeltaTime);

            AssertRotation(Quaternion.identity, correction, 0.1f);
        }

        Quaternion Step(Quaternion pelvis) => _filter.Update(pelvis, SmoothingTime, DeltaTime);

        static void AssertRotation(Quaternion expected, Quaternion actual, float tolerance) =>
            Assert.Less(
                Quaternion.Angle(expected, actual),
                tolerance,
                $"Expected {expected.eulerAngles} but was {actual.eulerAngles}.");
    }
}
