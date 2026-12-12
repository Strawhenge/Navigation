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
    // Away from the NavMesh, a trip ends as Inaccessible without the agent ever being enabled. Enabling it there
    // made Unity warn that it couldn't place the agent, and each area cost set on it logged an error.
    public class DestinationOffNavMeshTests
    {
        const float Speed = 5f;
        const float Timeout = 10f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Target = new(10f, 0f, 0f);
        static readonly Vector3 OffTheNavMesh = new(100f, 0f, 100f);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        DestinationScript _destination;
        NavMeshAgent _navMeshAgent;
        bool _agentWasEnabled;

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
            _agentWasEnabled = false;

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        // Baseline for the tests below: on the NavMesh, the same request arrives, and nothing is logged.
        [UnityTest]
        public IEnumerator Trip_from_the_NavMesh_arrives_without_logging()
        {
            Create(Vector3.zero);
            yield return null;

            GoTo();
            yield return WaitForCallback();

            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.Less(Vector3.Distance(Target, _destination.transform.position), ArrivalTolerance);
            Assert.IsTrue(_agentWasEnabled, "Setup failed: the agent should have been enabled for the trip.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Trip_from_off_the_NavMesh_is_inaccessible_without_enabling_the_agent()
        {
            Create(OffTheNavMesh);
            yield return null;

            GoTo();
            yield return WaitForCallback();

            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Inaccessible, _results[0]);
            Assert.IsFalse(_agentWasEnabled, "The agent shouldn't be enabled away from the NavMesh.");
            LogAssert.NoUnexpectedReceived();
        }

        // DestinationScript disabled mid-trip, the character moved off the NavMesh meanwhile (carried, ragdolled),
        // then enabled again.
        [UnityTest]
        public IEnumerator Resuming_off_the_NavMesh_is_inaccessible_without_enabling_the_agent()
        {
            Create(Vector3.zero);
            yield return null;

            GoTo();
            yield return WaitUntil(() => _destination.transform.position.x > 1f);
            Assert.Greater(_destination.transform.position.x, 1f, "Setup failed: the character never set off.");

            _destination.enabled = false;
            yield return null;
            Assert.IsFalse(_navMeshAgent.enabled, "Setup failed: disabling the script should disable the agent.");

            _destination.transform.position = OffTheNavMesh;
            _agentWasEnabled = false;
            _destination.enabled = true;
            yield return WaitForCallback();

            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Inaccessible, _results[0]);
            Assert.IsFalse(_agentWasEnabled, "The agent shouldn't be enabled away from the NavMesh.");
            LogAssert.NoUnexpectedReceived();
        }

        void GoTo()
        {
            _destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(Target)
                .WithSpeed(Speed)
                .Callback(result => _results.Add(result))
                .Build());

            // GoTo goes no further than Preparing until the next update.
            _agentWasEnabled |= _navMeshAgent.enabled;
        }

        IEnumerator WaitForCallback()
        {
            yield return WaitUntil(() => _results.Count > 0);
            Assert.IsNotEmpty(_results, "The request was never called back.");

            // Long enough for a second callback to show up, if there were one.
            yield return null;
            yield return null;
        }

        // Checks each frame whether the agent has been enabled.
        IEnumerator WaitUntil(Func<bool> condition)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
                _agentWasEnabled |= _navMeshAgent.enabled;
            }
        }

        void Create(Vector3 position)
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            _destination = DestinationTestCharacter.Create(position, _created);
            _navMeshAgent = _destination.GetComponent<NavMeshAgent>();
        }
    }
}
