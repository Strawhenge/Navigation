using NUnit.Framework;
using Strawhenge.Navigation.Unity.Facing;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace Strawhenge.Navigation.Unity.Tests
{
    public class FacingTargetTests
    {
        const float Tolerance = 0.001f;

        [Test]
        public void Point_gives_the_flat_direction_to_it()
        {
            var target = FacingTarget.Towards(new Vector3(3f, 10f, 4f));

            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out var direction));
            Assert.AreEqual(0f, direction.y, Tolerance, "Height should be ignored.");
            Assert.AreEqual(0.6f, direction.x, Tolerance);
            Assert.AreEqual(0.8f, direction.z, Tolerance);
        }

        [Test]
#pragma warning disable AccessToModifiedClosure // The test changes the captured value on purpose.
        public void Moving_point_is_read_each_time()
        {
            var position = new Vector3(1f, 0f, 0f);
            var target = FacingTarget.Towards(() => position);

            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out var first));
            position = new Vector3(0f, 0f, 1f);
            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out var second));

            Assert.AreEqual(Vector3.right, first);
            Assert.AreEqual(Vector3.forward, second);
        }
#pragma warning restore AccessToModifiedClosure

        // As for a destroyed transform: the target has gone.
        [Test]
#pragma warning disable AccessToModifiedClosure // The test changes the captured value on purpose.
        public void Moving_point_giving_null_is_no_target_until_it_gives_a_point_again()
        {
            Vector3? position = new Vector3(1f, 0f, 0f);
            var target = FacingTarget.Towards(() => position);
            Assert.IsTrue(target.TryGetPosition(out _), "Setup failed: the point should be a target.");

            position = null;
            Assert.IsFalse(target.TryGetPosition(out _), "Null should be no target.");
            Assert.IsFalse(target.TryGetDirection(Vector3.zero, out _));

            position = new Vector3(0f, 0f, 1f);
            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out var direction));
            Assert.AreEqual(Vector3.forward, direction);
        }
#pragma warning restore AccessToModifiedClosure

        [Test]
        public void Target_within_the_dead_zone_gives_no_direction()
        {
            var target = FacingTarget.Towards(new Vector3(0.4f, 0f, 0f), deadZone: 0.5f);

            Assert.IsFalse(target.TryGetDirection(Vector3.zero, out _));
        }

        // Baseline for the test above.
        [Test]
        public void Target_just_beyond_the_dead_zone_gives_a_direction()
        {
            var target = FacingTarget.Towards(new Vector3(0.6f, 0f, 0f), deadZone: 0.5f);

            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out _));
        }

        [Test]
        public void Dead_zone_is_measured_flat()
        {
            var target = FacingTarget.Towards(new Vector3(0.4f, 10f, 0f), deadZone: 0.5f);

            Assert.IsFalse(target.TryGetDirection(Vector3.zero, out _),
                "A target above the character is still on top of it.");
        }

        [UnityTest]
        public IEnumerator Transform_target_follows_the_transform_until_it_is_destroyed()
        {
            var obj = new GameObject("Target");
            obj.transform.position = new Vector3(5f, 0f, 0f);
            var target = FacingTarget.Towards(obj.transform);

            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out var direction));
            Assert.AreEqual(Vector3.right, direction);

            obj.transform.position = new Vector3(0f, 0f, 5f);
            Assert.IsTrue(target.TryGetDirection(Vector3.zero, out direction));
            Assert.AreEqual(Vector3.forward, direction);

            Object.Destroy(obj);
            yield return null;

            Assert.IsFalse(target.TryGetPosition(out _), "A destroyed transform is no target.");
            Assert.IsFalse(target.TryGetDirection(Vector3.zero, out _));
        }
    }
}