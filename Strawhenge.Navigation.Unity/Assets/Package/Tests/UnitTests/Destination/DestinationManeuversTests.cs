using NUnit.Framework;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Destination.PriorityManager;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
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
    // Maneuvers disabled (MovementRestrictions.DisableManeuvers, e.g. while grappling) on a trip: no pivots, and
    // paths leave out the Jump area. Jump and drop links can't be built in code (they'd be manual links), so a
    // corridor in the Jump area stands in for them: what matters is that the path doesn't use the area.
    public class DestinationManeuversTests
    {
        const int PivotId = 1;
        const float Speed = 3f;
        const float Timeout = 5f;

        // Any path corner this far along z is on the detour; the corridor stays at z = 0.
        const float DetourZ = 10f;

        static readonly Vector3 Start = new(0, 0, 0);
        static readonly Vector3 Goal = new(20, 0, 0);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        NavMeshAgent _navMeshAgent;
        DestinationController _controller;
        int _pivotCount;
        int _pivotCancelledCount;

        static int JumpArea => NavMesh.GetAreaFromName("Jump");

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
            _pivotCount = 0;
            _pivotCancelledCount = 0;

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Trip_goes_round_the_jump_area_only_while_disabled()
        {
            yield return SetUp(withDetour: true);

            yield return StartTrip();
            Assert.IsFalse(IsOnDetour(), "Setup failed: the trip should go through the Jump area normally.");
            _controller.Cancel();

            _controller.SetManeuversDisabled(true);
            yield return StartTrip();
            Assert.IsTrue(IsOnDetour(), "The path shouldn't use the Jump area while maneuvers are disabled.");
            _controller.Cancel();

            _controller.SetManeuversDisabled(false);
            yield return StartTrip();
            Assert.IsFalse(IsOnDetour(), "The path should use the Jump area again.");
        }

        [UnityTest]
        public IEnumerator Trip_under_way_is_given_a_new_path_both_ways()
        {
            yield return SetUp(withDetour: true);
            yield return StartTrip();
            Assert.IsFalse(IsOnDetour(), "Setup failed: the trip should go through the Jump area normally.");

            _controller.SetManeuversDisabled(true);
            yield return TickUntil(() => HasPath() && IsOnDetour());
            Assert.IsTrue(IsOnDetour(), "The trip should go round once maneuvers are disabled.");

            _controller.SetManeuversDisabled(false);
            yield return TickUntil(() => HasPath() && !IsOnDetour());
            Assert.IsFalse(IsOnDetour(), "The trip should use the Jump area once they're enabled.");
            Assert.IsEmpty(_results, "The trip should carry on throughout.");
        }

        [UnityTest]
        public IEnumerator Trip_with_no_other_way_ends_as_inaccessible()
        {
            yield return SetUp(withDetour: false);
            Assert.IsTrue(_controller.IsLocationAccessible(Goal), "Setup failed: the goal should be accessible.");
            yield return StartTrip();

            _controller.SetManeuversDisabled(true);
            Assert.IsFalse(_controller.IsLocationAccessible(Goal));
            yield return TickUntil(() => _results.Count > 0);

            CollectionAssert.AreEqual(new[] { DestinationResult.Inaccessible }, _results);
            Assert.IsFalse(_controller.IsActive);

            _controller.SetManeuversDisabled(false);
            Assert.IsTrue(_controller.IsLocationAccessible(Goal));
        }

        [UnityTest]
        public IEnumerator Trip_sets_off_without_a_pivot_while_disabled()
        {
            yield return SetUp(withDetour: true, withPivot: true);
            _controller.SetManeuversDisabled(true);

            yield return StartTrip();

            Assert.AreEqual(0, _pivotCount);
        }

        // The baseline too: the trip does set off with the pivot normally.
        [UnityTest]
        public IEnumerator Disabling_abandons_a_pivot_and_the_trip_carries_on()
        {
            yield return SetUp(withDetour: true, withPivot: true);
            GoTo();
            _controller.Update(Time.deltaTime);
            Assert.AreEqual(1, _pivotCount, "Setup failed: the trip should set off with a pivot.");

            _controller.SetManeuversDisabled(true);

            Assert.AreEqual(1, _pivotCancelledCount, "The pivot should be cancelled once.");
            yield return TickUntil(() => _controller.CurrentVelocity.magnitude > 0.5f);
            Assert.Greater(_controller.CurrentVelocity.magnitude, 0.5f, "The trip should set off.");
            Assert.AreEqual(1, _pivotCount, "It shouldn't pivot again.");
            Assert.IsEmpty(_results, "The trip shouldn't have ended.");
        }

        [UnityTest]
        public IEnumerator Disabling_stops_a_pivot_whose_trip_was_cancelled()
        {
            yield return SetUp(withDetour: true, withPivot: true);
            GoTo();
            _controller.Update(Time.deltaTime);
            _controller.Cancel();
            Assert.IsTrue(_controller.IsActive, "Setup failed: the pivot should outlast its trip.");

            _controller.SetManeuversDisabled(true);

            Assert.IsFalse(_controller.IsActive, "There's nothing to carry on with.");
            CollectionAssert.AreEqual(new[] { DestinationResult.Cancelled }, _results);
        }

        [UnityTest]
        public IEnumerator Disabling_leaves_a_paused_trip_paused()
        {
            yield return SetUp(withDetour: true);
            yield return StartTrip();
            var pause = _controller.Pause();

            _controller.SetManeuversDisabled(true);
            Assert.IsTrue(_controller.IsPaused);
            Assert.IsFalse(_navMeshAgent.enabled, "The agent should stay off while paused.");

            pause.Release();
            _controller.Update(Time.deltaTime);
            yield return TickUntil(HasPath);
            Assert.IsTrue(IsOnDetour(), "The trip should resume without the Jump area.");
        }

        IEnumerator StartTrip()
        {
            GoTo();

            // Update at least once, so the path is this trip's.
            yield return null;
            _controller.Update(Time.deltaTime);
            yield return TickUntil(HasPath);

            Assert.IsTrue(HasPath(), "Setup failed: the agent never got a path.");
            _results.Clear();
        }

        void GoTo() =>
            _controller.GoTo(DestinationArgs.GoToExactly(Goal).WithSpeed(Speed).Callback(_results.Add).Build());

        bool HasPath() =>
            _navMeshAgent.enabled && _navMeshAgent.hasPath && !_navMeshAgent.pathPending;

        bool IsOnDetour()
        {
            foreach (var corner in _navMeshAgent.path.corners)
            {
                if (corner.z > DetourZ)
                    return true;
            }

            return false;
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

        // Start and goal pads 20 m apart, joined by a corridor in the Jump area and, with the detour, by a walkable way
        // round about 60 m long.
        IEnumerator SetUp(bool withDetour, bool withPivot = false)
        {
            var boxes = new List<NavMeshBuildSource>
            {
                TestNavMesh.Box(center: Start, size: new Vector2(4, 4)),
                TestNavMesh.Box(center: Goal, size: new Vector2(4, 4)),
                TestNavMesh.Box(center: new Vector3(10, 0, 0), size: new Vector2(16, 2), area: JumpArea)
            };

            if (withDetour)
            {
                boxes.Add(TestNavMesh.Box(center: new Vector3(0, 0, 11), size: new Vector2(4, 18)));
                boxes.Add(TestNavMesh.Box(center: new Vector3(10, 0, 22), size: new Vector2(24, 4)));
                boxes.Add(TestNavMesh.Box(center: new Vector3(20, 0, 11), size: new Vector2(4, 18)));
            }

            _navMesh = TestNavMesh.Build(_created, boxes.ToArray());
            CreateController(withPivot);
            yield return null;
        }

        // Faces away from the corridor and the detour, so a trip either way starts with the pivot, if there is one.
        void CreateController(bool withPivot)
        {
            var character = new GameObject("Agent");
            character.SetActive(false);
            character.transform.SetPositionAndRotation(Start, Quaternion.LookRotation(new Vector3(-1f, 0f, -1f)));
            _created.Add(character);

            // Starts disabled, as it is while idle; Preparing enables it.
            _navMeshAgent = character.AddComponent<NavMeshAgent>();
            _navMeshAgent.baseOffset = 0;
            _navMeshAgent.enabled = false;
            character.SetActive(true);

            var logger = new FakeLogger();
            var agent = new Agent(
                _navMeshAgent,
                new FakeNavMeshAgentModes(NavMesh.AllAreas, NavMesh.AllAreas),
                new AgentPriorityManager(),
                logger);

            var settings = new FakeDestinationSettings();

            if (withPivot)
            {
                settings.StationaryPivots = new IPivotProfile[]
                {
                    new FakePivotProfile(
                        PivotId,
                        new SerializedFloatRange(0f, 0.5f),
                        new SerializedFloatRange(90f, 180f),
                        new SerializedFloatRange(-180f, -90f))
                };
            }

            _controller = new DestinationController(agent, logger, settings);
            _controller.PivotRequested += _ => _pivotCount++;
            _controller.PivotCancelled += () => _pivotCancelledCount++;
        }
    }
}
