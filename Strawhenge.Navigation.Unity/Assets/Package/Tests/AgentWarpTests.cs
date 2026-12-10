using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Agent.Warp warns through the logger when NavMeshAgent.Warp fails, as it does far from the NavMesh.
    public class AgentWarpTests
    {
        static readonly Vector3 OffNavMesh = new(100, 0, 100);

        readonly List<Object> _created = new();
        NavMeshDataInstance _navMesh;
        FakeLogger _logger;
        Agent _agent;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(10, 10)));

            var character = new GameObject("Agent");
            _created.Add(character);

            var navMeshAgent = character.AddComponent<NavMeshAgent>();
            navMeshAgent.baseOffset = 0;

            _logger = new FakeLogger();
            _agent = new Agent(
                navMeshAgent,
                new FixedNavMeshAgentModes(NavMesh.AllAreas),
                new AgentPriorityManager(),
                _logger);

            yield return null;
        }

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

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [Test]
        public void Warp_onto_the_NavMesh_logs_nothing()
        {
            _agent.Warp(new Vector3(2, 0, 2));

            Assert.IsEmpty(_logger.Warnings);
        }

        [Test]
        public void Warp_off_the_NavMesh_logs_a_warning()
        {
            _agent.Warp(OffNavMesh);

            Assert.AreEqual(1, _logger.Warnings.Count);
        }
    }
}
