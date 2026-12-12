using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // DestinationController.FacingTarget: a strafe trip turns to face it while moving; other trips follow their
    // path. The trip goes towards +x, the target is towards +z, and the character starts facing -z.
    public class DestinationFacingTests
    {
        const float Speed = 2f;
        const float Timeout = 10f;
        const float AngleTolerance = 5f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Destination = new(10f, 0f, 0f);
        static readonly Vector3 FacingPoint = new(5f, 0f, 1000f);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        DestinationScript _destination;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_navMesh.valid)
                _navMesh.Remove();

            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();
            _results.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Strafe_trip_turns_to_face_the_target_while_moving_and_arrives()
        {
            yield return StartTrip(strafe: true);
            yield return WaitUntil(() => _destination.transform.position.x > 5f);

            Assert.Less(Vector3.Angle(Vector3.forward, Forward()), AngleTolerance, "The character should face the target.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.Less(Vector3.Distance(Destination, _destination.transform.position), ArrivalTolerance);
        }

        // Baseline for the test above: with no target, a strafe trip keeps the facing it started with.
        [UnityTest]
        public IEnumerator Strafe_trip_without_a_target_keeps_its_facing()
        {
            yield return StartTrip(strafe: true, withTarget: false);
            yield return WaitUntil(() => _destination.transform.position.x > 5f);

            Assert.Less(Vector3.Angle(Vector3.back, Forward()), AngleTolerance, "The character should keep its facing.");
        }

        [UnityTest]
        public IEnumerator Trip_without_strafing_follows_its_path()
        {
            yield return StartTrip(strafe: false);
            yield return WaitUntil(() => _destination.transform.position.x > 5f);

            Assert.Less(Vector3.Angle(Vector3.right, Forward()), AngleTolerance, "The character should face along its path.");
        }

        IEnumerator StartTrip(bool strafe, bool withTarget = true)
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            _destination.transform.rotation = Quaternion.LookRotation(Vector3.back);
            yield return null;

            if (withTarget)
                _destination.DestinationController.FacingTarget = FacingTarget.Towards(FacingPoint);

            var builder = DestinationArgs
                .GoToExactly(Destination)
                .WithSpeed(Speed)
                .Callback(result => _results.Add(result));

            if (strafe)
                builder = builder.Strafe();

            _destination.DestinationController.GoTo(builder.Build());
        }

        Vector3 Forward()
        {
            var forward = _destination.transform.forward;
            forward.y = 0f;
            return forward;
        }

        static IEnumerator WaitUntil(Func<bool> condition)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsTrue(condition(), "Setup failed: timed out waiting.");
        }
    }
}
