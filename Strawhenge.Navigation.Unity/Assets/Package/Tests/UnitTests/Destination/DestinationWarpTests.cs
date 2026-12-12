using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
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
    // DestinationController.Warp: idle, only the transform moves; on a trip, the trip starts again from the new
    // position, and still ends with exactly one callback.
    public class DestinationWarpTests
    {
        const float Speed = 5f;
        const float Timeout = 10f;
        const float PositionTolerance = 0.1f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Target = new(10f, 0f, 0f);
        static readonly Vector3 Elsewhere = new(-10f, 0f, 8f);
        static readonly Vector3 OffTheNavMesh = new(100f, 0f, 100f);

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
        public IEnumerator Warp_while_idle_moves_the_transform_and_leaves_the_agent_off()
        {
            Create();
            yield return null;
            var rotation = Quaternion.Euler(0f, 90f, 0f);

            _destination.DestinationController.Warp(Elsewhere, rotation);
            yield return null;

            Assert.Less(Vector3.Distance(Elsewhere, _destination.transform.position), PositionTolerance);
            Assert.Less(Quaternion.Angle(rotation, _destination.transform.rotation), 1f, "Wrong facing.");
            Assert.IsFalse(_destination.DestinationController.IsActive, "Warping shouldn't start a trip.");
            Assert.IsFalse(_destination.GetComponent<NavMeshAgent>().enabled, "The agent should stay off while idle.");
        }

        [UnityTest]
        public IEnumerator Warp_on_a_trip_carries_on_from_the_new_position_and_arrives_once()
        {
            yield return StartTrip();

            _destination.DestinationController.Warp(Elsewhere);

            Assert.Less(Vector3.Distance(Elsewhere, _destination.transform.position), PositionTolerance,
                "The character should be at the new position straight away.");
            Assert.IsTrue(_destination.DestinationController.IsActive, "The trip should carry on.");

            yield return WaitForCallback();

            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.Less(Vector3.Distance(Target, _destination.transform.position), ArrivalTolerance,
                "The character should have arrived.");
        }

        [UnityTest]
        public IEnumerator Warp_on_a_trip_off_the_NavMesh_ends_it_as_inaccessible()
        {
            yield return StartTrip();

            _destination.DestinationController.Warp(OffTheNavMesh);
            yield return WaitForCallback();

            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Inaccessible, _results[0]);
            Assert.IsFalse(_destination.DestinationController.IsActive);
            LogAssert.NoUnexpectedReceived();
        }

        IEnumerator StartTrip()
        {
            Create();
            yield return null;

            _destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(Target)
                .WithSpeed(Speed)
                .Callback(result => _results.Add(result))
                .Build());

            yield return WaitUntil(() => _destination.transform.position.x > 1f);
            Assert.Greater(_destination.transform.position.x, 1f, "Setup failed: the character never set off.");
            Assert.IsEmpty(_results, "Setup failed: the request ended before the warp.");
        }

        IEnumerator WaitForCallback()
        {
            yield return WaitUntil(() => _results.Count > 0);
            Assert.IsNotEmpty(_results, "The request was never called back.");

            // Long enough for a second callback to show up, if there were one.
            yield return null;
            yield return null;
        }

        static IEnumerator WaitUntil(Func<bool> condition)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
        }

        void Create()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created);
        }
    }
}
