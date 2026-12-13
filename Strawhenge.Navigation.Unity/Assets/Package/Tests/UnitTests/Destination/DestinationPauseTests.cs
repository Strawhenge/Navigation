using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.PriorityManager;
using Strawhenge.Navigation.Unity.Tests.Fakes;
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
    // While a DestinationPause is held (e.g. the character is ragdolled), the trip is paused: the agent is
    // disabled and gives up its avoidance priority slot straight away, then the trip carries on once the last
    // pause is released.
    public class DestinationPauseTests
    {
        const float Speed = 3f;
        const float MovingSpeed = 0.5f;
        const float Timeout = 5f;
        const float PauseTime = 0.3f;
        const float StoppedTolerance = 0.05f;
        const float DestinationTolerance = 0.5f;

        // With a fresh AgentPriorityManager, default reserves the most important slot.
        const int MostImportant = 0;

        // Close enough to reach well within Timeout after the pause.
        static readonly Vector3 Destination = new(8, 0, 0);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        NavMeshAgent _navMeshAgent;
        DestinationPause _pause;
        AgentPriorityManager _priorityManager;
        DestinationController _controller;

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
        public IEnumerator Agent_is_disabled_as_soon_as_a_pause_is_taken()
        {
            yield return StartMoving();

            _pause = _controller.Pause();

            Assert.IsFalse(_navMeshAgent.enabled, "The agent should be disabled as soon as the pause starts.");
        }

        [UnityTest]
        public IEnumerator Agent_is_disabled_as_soon_as_a_trip_is_cancelled()
        {
            yield return StartMoving();

            _controller.Cancel();

            Assert.IsFalse(_navMeshAgent.enabled, "The agent should be disabled as soon as the trip is cancelled.");
        }

        // A trip cancelled in reaction to whatever then takes a pause (an AI reacting to its character being
        // ragdolled): the pause has no trip to pause, so the agent must already be off.
        [UnityTest]
        public IEnumerator Agent_is_disabled_when_a_pause_is_taken_straight_after_cancelling()
        {
            yield return StartMoving();

            _controller.Cancel();
            _pause = _controller.Pause();

            Assert.IsFalse(_navMeshAgent.enabled, "The agent should be off before the next update.");
        }

        [UnityTest]
        public IEnumerator Priority_slot_is_freed_as_soon_as_a_pause_is_taken()
        {
            yield return StartMoving();

            Assert.AreEqual(
                MostImportant,
                _navMeshAgent.avoidancePriority,
                "Setup failed: the moving agent should hold the most important slot.");

            _pause = _controller.Pause();

            var other = CreateNavMeshAgent("Other");
            _priorityManager.ReserveHighPriority(other);

            Assert.AreEqual(
                MostImportant,
                other.avoidancePriority,
                "The paused agent should have given up its slot as soon as the pause started.");
        }

        [UnityTest]
        public IEnumerator Character_stays_put_while_paused_then_carries_on_to_the_destination()
        {
            yield return StartMoving();

            _pause = _controller.Pause();

            var pausedAt = _navMeshAgent.transform.position;
            yield return Tick(PauseTime);

            Assert.Less(
                Vector3.Distance(pausedAt, _navMeshAgent.transform.position),
                StoppedTolerance,
                "The character should stay put while paused.");
            Assert.IsEmpty(_results, "A pause shouldn't end the trip.");

            _pause.Release();
            yield return TickUntil(() => _results.Count > 0);

            Assert.AreEqual(
                1,
                _results.Count,
                $"The trip should be called back once. The character got to {_navMeshAgent.transform.position} " +
                $"(agent enabled: {_navMeshAgent.enabled}).");
            Assert.IsTrue(_results[0].IsAtDestination, "The trip should carry on to its destination.");
            Assert.Less(
                Vector3.Distance(Destination, _navMeshAgent.transform.position),
                DestinationTolerance,
                $"The character should end at {Destination}, but it's at {_navMeshAgent.transform.position}.");
        }

        [UnityTest]
        public IEnumerator Trip_stays_paused_until_every_pause_is_released()
        {
            yield return StartMoving();

            var first = _controller.Pause();
            var second = _controller.Pause();
            first.Release();
            var pausedAt = _navMeshAgent.transform.position;
            yield return Tick(PauseTime);

            Assert.IsTrue(_controller.IsPaused, "The trip should stay paused while a pause is held.");
            Assert.Less(Vector3.Distance(pausedAt, _navMeshAgent.transform.position), StoppedTolerance,
                "The character moved while a pause was still held.");

            second.Release();
            yield return TickUntil(() => _results.Count > 0);

            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.IsTrue(_results[0].IsAtDestination, "The trip should carry on to its destination.");
        }

        [UnityTest]
        public IEnumerator Releasing_a_pause_twice_does_not_release_another()
        {
            yield return StartMoving();

            var first = _controller.Pause();
            _controller.Pause();
            first.Release();
            first.Release();
            yield return Tick(PauseTime);

            Assert.IsTrue(first.IsReleased);
            Assert.IsTrue(_controller.IsPaused, "The other pause is still held.");
            Assert.IsFalse(_navMeshAgent.enabled, "The agent should stay disabled.");
        }

        [UnityTest]
        public IEnumerator Trip_requested_while_a_pause_is_held_starts_once_it_is_released()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60, 60)));
            CreateController();
            yield return null;

            var pause = _controller.Pause();
            Assert.IsFalse(_controller.IsPaused, "Nothing is paused without a trip.");

            _controller.GoTo(DestinationArgs.GoToExactly(Destination).WithSpeed(Speed).Callback(_results.Add).Build());
            var startedAt = _navMeshAgent.transform.position;
            yield return Tick(PauseTime);

            Assert.IsTrue(_controller.IsActive, "The trip should be active.");
            Assert.IsTrue(_controller.IsPaused, "The trip should start paused.");
            Assert.IsFalse(_navMeshAgent.enabled, "The agent shouldn't be enabled while paused.");
            Assert.Less(Vector3.Distance(startedAt, _navMeshAgent.transform.position), StoppedTolerance,
                "The character moved while paused.");

            pause.Release();
            yield return TickUntil(() => _results.Count > 0);

            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.IsTrue(_results[0].IsAtDestination, "The trip should go ahead once the pause is released.");
        }

        [UnityTest]
        public IEnumerator New_request_while_paused_stays_paused_then_goes_to_the_new_destination()
        {
            yield return StartMoving();
            var pause = _controller.Pause();
            var newDestination = new Vector3(0, 0, 8);
            var newResults = new List<DestinationResult>();

            _controller.GoTo(DestinationArgs.GoToExactly(newDestination).WithSpeed(Speed).Callback(newResults.Add).Build());
            yield return Tick(PauseTime);

            Assert.AreEqual(1, _results.Count, "The first request should be called back.");
            Assert.IsTrue(_results[0].HasNewDestination);
            Assert.IsTrue(_controller.IsPaused, "The new request should wait for the pause.");

            pause.Release();
            yield return TickUntil(() => newResults.Count > 0);

            Assert.AreEqual(1, newResults.Count, "The new request should be called back once.");
            Assert.IsTrue(newResults[0].IsAtDestination);
            Assert.Less(Vector3.Distance(newDestination, _navMeshAgent.transform.position), DestinationTolerance);
        }

        [UnityTest]
        public IEnumerator Cancel_while_paused_ends_the_trip()
        {
            yield return StartMoving();
            var pausedChanges = 0;
            _controller.PausedChanged += () => pausedChanges++;
            _controller.Pause();

            _controller.Cancel();

            Assert.AreEqual(1, _results.Count);
            Assert.IsTrue(_results[0].IsCancelled);
            Assert.IsFalse(_controller.IsActive);
            Assert.IsFalse(_controller.IsPaused);
            Assert.AreEqual(2, pausedChanges, "Paused, then no longer paused once the trip ended.");
        }

        [UnityTest]
        public IEnumerator Paused_changed_is_raised_only_when_the_trip_starts_or_stops_being_paused()
        {
            yield return StartMoving();
            var pausedChanges = 0;
            _controller.PausedChanged += () => pausedChanges++;

            var first = _controller.Pause();
            Assert.AreEqual(1, pausedChanges, "The first pause should pause the trip.");

            var second = _controller.Pause();
            first.Release();
            Assert.AreEqual(1, pausedChanges, "Still paused: nothing changed.");

            second.Release();
            Assert.AreEqual(2, pausedChanges, "The last release should resume the trip.");
            Assert.IsFalse(_controller.IsPaused);
        }

        // A warp restarts the trip from the new position without pausing it, so nothing that follows the pause
        // (LocomotionToggleScript, say) reacts to it.
        [UnityTest]
        public IEnumerator Warp_mid_trip_is_not_a_pause()
        {
            yield return StartMoving();
            var pausedChanges = 0;
            _controller.PausedChanged += () => pausedChanges++;

            _controller.Warp(new Vector3(0, 0, 5));
            Assert.IsFalse(_controller.IsPaused, "A warp isn't a pause.");

            yield return TickUntil(() => _results.Count > 0);

            Assert.AreEqual(0, pausedChanges, "PausedChanged shouldn't be raised for a warp.");
            Assert.AreEqual(1, _results.Count);
            Assert.IsTrue(_results[0].IsAtDestination, "The trip should carry on from the new position.");
        }

        IEnumerator StartMoving()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60, 60)));
            CreateController();

            _controller.GoTo(DestinationArgs
                .GoToExactly(Destination)
                .WithSpeed(Speed)
                .Callback(_results.Add)
                .Build());

            yield return TickUntil(() => _navMeshAgent.enabled && _navMeshAgent.velocity.magnitude > MovingSpeed);

            Assert.IsTrue(_navMeshAgent.enabled, "Setup failed: the agent should be enabled while moving.");
            Assert.Greater(
                _navMeshAgent.velocity.magnitude,
                MovingSpeed,
                "Setup failed: the agent should be moving before the pause.");
        }

        void CreateController()
        {
            _navMeshAgent = CreateNavMeshAgent("Agent");
            _priorityManager = new AgentPriorityManager();

            var logger = new FakeLogger();
            var agent = new Agent(_navMeshAgent, new FixedNavMeshAgentModes(NavMesh.AllAreas), _priorityManager, logger);
            _controller = new DestinationController(agent, logger, new FakeDestinationSettings());
        }

        // Starts disabled, as it is while idle; Preparing enables it.
        NavMeshAgent CreateNavMeshAgent(string name)
        {
            var character = new GameObject(name);
            character.SetActive(false);
            _created.Add(character);

            var navMeshAgent = character.AddComponent<NavMeshAgent>();
            navMeshAgent.baseOffset = 0;
            navMeshAgent.enabled = false;
            character.SetActive(true);

            return navMeshAgent;
        }

        IEnumerator Tick(float duration)
        {
            var elapsed = 0f;

            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
                _controller.Update(Time.deltaTime);
            }
        }

        IEnumerator TickUntil(Func<bool> condition)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
                _controller.Update(Time.deltaTime);
            }
        }
    }
}
