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
    // A NavMeshObstacle given to DestinationScript stands in for the agent while it's off, so other agents'
    // avoidance still sees the character: it's on while idle or paused, and off while the agent is on a trip.
    public class DestinationObstacleTests
    {
        const float Speed = 3f;
        const float MovingSpeed = 0.5f;
        const float Timeout = 5f;
        const float PauseTime = 0.3f;

        static readonly Vector3 Destination = new(8, 0, 0);
        static readonly Vector3 OffTheNavMesh = new(100, 0, 0);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        DestinationScript _destination;
        NavMeshAgent _agent;
        NavMeshObstacle _obstacle;

        [SetUp]
        public void SetUp()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60, 60)));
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
            _results.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Obstacle_is_on_while_idle()
        {
            CreateCharacter();
            yield return null;

            Assert.IsFalse(_agent.enabled, "Setup failed: the agent should be off while idle.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be on while idle.");
            LogAssert.NoUnexpectedReceived();
        }

        // DestinationController doesn't disable the agent on every idle update, so one left enabled in a prefab
        // must be turned off as DestinationScript is enabled, before any update.
        [UnityTest]
        public IEnumerator Agent_that_starts_enabled_is_off_with_the_obstacle_on_before_the_first_update()
        {
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created, obstacle: true, agentEnabled: true);
            _agent = _destination.GetComponent<NavMeshAgent>();
            _obstacle = _destination.GetComponent<NavMeshObstacle>();

            Assert.IsFalse(_agent.enabled, "The agent should be off as soon as the character is enabled.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be on as soon as the character is enabled.");

            yield return null;

            Assert.IsFalse(_agent.enabled, "The agent should stay off while idle.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should stay on while idle.");
            LogAssert.NoUnexpectedReceived();
        }

        // Nothing turns the agent off again each update while idle, so it must stay off after a trip by itself.
        [UnityTest]
        public IEnumerator Agent_stays_off_while_idle_after_arriving()
        {
            yield return StartMoving();
            yield return WaitUntil(() => _results.Count > 0);

            Assert.IsTrue(
                _results.Count == 1 && _results[0].IsAtDestination,
                "Setup failed: the trip should arrive.");

            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;

                Assert.IsFalse(_agent.enabled, $"The agent should stay off while idle (frame {frame}).");
                Assert.IsTrue(_obstacle.enabled, $"The obstacle should stay on while idle (frame {frame}).");
            }

            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_is_off_while_on_a_trip()
        {
            yield return StartMoving();

            Assert.IsFalse(_obstacle.enabled, "The obstacle should be off while the agent is on a trip.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_is_back_on_after_arriving()
        {
            yield return StartMoving();
            yield return WaitUntil(() => _results.Count > 0);

            Assert.IsTrue(
                _results.Count == 1 && _results[0].IsAtDestination,
                "Setup failed: the trip should arrive.");
            yield return null;

            Assert.IsFalse(_agent.enabled, "Setup failed: the agent should be off after arriving.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be back on after arriving.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_is_back_on_after_cancelling()
        {
            yield return StartMoving();

            _destination.DestinationController.Cancel();
            yield return null;

            Assert.IsFalse(_agent.enabled, "Setup failed: the agent should be off after cancelling.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be back on after cancelling.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_stays_on_when_the_destination_is_inaccessible()
        {
            CreateCharacter();
            GoTo(OffTheNavMesh);
            yield return WaitUntil(() => _results.Count > 0);

            Assert.IsTrue(
                _results.Count == 1 && _results[0].IsDestinationInaccessible,
                "Setup failed: the trip should be inaccessible.");
            yield return null;

            Assert.IsFalse(_agent.enabled, "Setup failed: the agent should be off.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be on after an inaccessible trip.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_is_on_while_paused_and_off_once_the_trip_restarts()
        {
            yield return StartMoving();

            var pause = _destination.DestinationController.Pause();

            Assert.IsFalse(_agent.enabled, "Setup failed: the agent should be off as soon as the pause starts.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be on as soon as the pause starts.");

            yield return WaitFor(PauseTime);

            Assert.IsTrue(_obstacle.enabled, "The obstacle should stay on while paused.");

            pause.Release();
            yield return WaitUntil(() => _agent.enabled);

            Assert.IsTrue(_agent.enabled, "Setup failed: the trip should restart once the pause is released.");
            Assert.IsFalse(_obstacle.enabled, "The obstacle should be off once the trip restarts.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Obstacle_follows_the_destination_script_being_disabled_and_enabled_mid_trip()
        {
            yield return StartMoving();

            _destination.enabled = false;

            Assert.IsFalse(_agent.enabled, "Setup failed: disabling the script should turn the agent off.");
            Assert.IsTrue(_obstacle.enabled, "The obstacle should be on while the script is disabled.");

            yield return null;
            _destination.enabled = true;

            Assert.IsTrue(_agent.enabled, "Setup failed: enabling the script should turn the agent back on.");
            Assert.IsFalse(_obstacle.enabled, "The obstacle should be off once the script is enabled again.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Agent_and_obstacle_are_never_both_on_or_both_off_through_a_trip()
        {
            CreateCharacter();
            GoTo(Destination);

            var paused = false;
            DestinationPause pause = null;
            var elapsed = 0f;

            while (_results.Count == 0 && elapsed < Timeout)
            {
                Assert.AreNotEqual(
                    _agent.enabled,
                    _obstacle.enabled,
                    $"The agent and obstacle should never match (both {(_agent.enabled ? "on" : "off")}).");

                // One pause partway, to cover pausing and restarting too.
                if (!paused && _agent.enabled && _agent.velocity.magnitude > MovingSpeed)
                {
                    pause = _destination.DestinationController.Pause();
                    paused = true;
                }
                else if (pause != null && elapsed > 1f)
                {
                    pause.Release();
                    pause = null;
                }

                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsTrue(paused, "Setup failed: the trip should have been paused partway.");
            Assert.IsTrue(
                _results.Count == 1 && _results[0].IsAtDestination,
                "Setup failed: the trip should arrive.");
            LogAssert.NoUnexpectedReceived();
        }

        // Baseline: the trip the obstacle tests rely on runs the same without one.
        [UnityTest]
        public IEnumerator Trip_without_an_obstacle_arrives()
        {
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            _agent = _destination.GetComponent<NavMeshAgent>();
            GoTo(Destination);

            yield return WaitUntil(() => _results.Count > 0);

            Assert.IsTrue(
                _results.Count == 1 && _results[0].IsAtDestination,
                "The trip should arrive without an obstacle.");
            LogAssert.NoUnexpectedReceived();
        }

        void CreateCharacter()
        {
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created, obstacle: true);
            _agent = _destination.GetComponent<NavMeshAgent>();
            _obstacle = _destination.GetComponent<NavMeshObstacle>();
        }

        void GoTo(Vector3 location) =>
            _destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(location)
                .WithSpeed(Speed)
                .Callback(_results.Add)
                .Build());

        IEnumerator StartMoving()
        {
            CreateCharacter();
            GoTo(Destination);

            yield return WaitUntil(() => _agent.enabled && _agent.velocity.magnitude > MovingSpeed);

            Assert.IsTrue(_agent.enabled, "Setup failed: the agent should be on while moving.");
            Assert.Greater(_agent.velocity.magnitude, MovingSpeed, "Setup failed: the agent should be moving.");
        }

        static IEnumerator WaitFor(float duration)
        {
            var elapsed = 0f;

            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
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
    }
}
