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
    // A request to a moving target (a transform or a Func) goes to wherever the target is now, not where it was when
    // the request was made, and ends once it's within the request's distance of it.
    public class MovingTargetTests
    {
        const float Speed = 5f;
        const float MovingSpeed = 1f;
        const float WithinDistance = 2f;
        const float DistanceTolerance = 0.3f;
        const float Timeout = 10f;

        // Longer than Moving waits between calculating paths.
        const float RepathTime = 0.5f;

        static readonly Vector3 TargetStart = new(10, 0, 0);

        // On the NavMesh, but nothing connects it to the rest.
        static readonly Vector3 Island = new(40, 0, 0);

        // Further above the NavMesh than approximate requests look for it.
        static readonly Vector3 OffTheNavMesh = new(10, 9, 0);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        DestinationController _controller;
        Transform _character;
        NavMeshAgent _navMeshAgent;
        Transform _target;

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
        public IEnumerator Trip_goes_to_where_the_target_moved_to()
        {
            yield return StartMoving(() => ToTarget());

            var movedTo = new Vector3(0, 0, 10);
            _target.position = movedTo;
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, movedTo), WithinDistance + DistanceTolerance);
        }

        // Baseline for the test above: a fixed location isn't followed.
        [UnityTest]
        public IEnumerator Trip_to_a_fixed_location_does_not_follow()
        {
            yield return StartMoving(() => Trip(DestinationArgs.GoToApproximately(TargetStart)));

            _target.position = new Vector3(0, 0, 10);
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            AssertStoppedShortOf(TargetStart);
        }

        [UnityTest]
        public IEnumerator Trip_follows_a_moving_point()
        {
            var point = TargetStart;
            yield return StartMoving(() => Trip(DestinationArgs.GoToApproximately(() => point)));

            point = new Vector3(0, 0, 10);
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, point), WithinDistance + DistanceTolerance);
        }

        [UnityTest]
        public IEnumerator Trip_ends_within_the_distance_of_a_target_that_keeps_moving()
        {
            yield return StartMoving(() => ToTarget());

            yield return WaitForResult(() => _target.position += new Vector3(0, 0, 2f * Time.deltaTime));

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, _target.position), WithinDistance + DistanceTolerance);
        }

        // The target steps away just as the agent gets to where it was.
        [UnityTest]
        public IEnumerator Trip_carries_on_when_the_target_moves_away_at_the_last_moment()
        {
            yield return StartMoving(() => ToTarget());
            yield return WaitUntil(() => DistanceToTarget() < WithinDistance + 0.5f);
            Assert.IsEmpty(_results, "Setup failed: the trip shouldn't have ended yet.");

            _target.position += new Vector3(6, 0, 0);
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(DistanceToTarget(), WithinDistance + DistanceTolerance);
        }

        [UnityTest]
        public IEnumerator Trip_ends_when_the_target_comes_to_the_character()
        {
            yield return StartMoving(() => ToTarget());

            _target.position = _character.position + new Vector3(0, 0, 1.5f);
            yield return WaitForResult(timeout: 0.5f);

            AssertResult(DestinationResult.Arrived);
            Assert.Less(DistanceToTarget(), WithinDistance + DistanceTolerance);
        }

        [UnityTest]
        public IEnumerator Path_is_calculated_again_only_when_the_target_moves_far_enough()
        {
            yield return StartMoving(() => ToTarget());
            var pathEnd = _navMeshAgent.pathEndPosition;

            _target.position += new Vector3(0, 0, 0.2f);
            yield return Wait(RepathTime);
            Assert.Less(
                Vector3.Distance(pathEnd, _navMeshAgent.pathEndPosition),
                0.01f,
                "A small movement shouldn't calculate the path again.");

            _target.position += new Vector3(0, 0, 3f);
            yield return Wait(RepathTime);
            Assert.Greater(
                Vector3.Distance(pathEnd, _navMeshAgent.pathEndPosition),
                2f,
                "The path should lead to where the target is now.");
            Assert.IsEmpty(_results);
        }

        [UnityTest]
        public IEnumerator Target_moving_does_not_stop_the_character()
        {
            yield return StartMoving(() => ToTarget());
            var minSpeed = float.MaxValue;

            yield return Wait(1f, () =>
            {
                _target.position += new Vector3(4f * Time.deltaTime, 0, 0);
                minSpeed = Mathf.Min(minSpeed, _controller.CurrentVelocity.magnitude);
            });

            Assert.Greater(minSpeed, MovingSpeed * 0.5f, "The character should keep moving while its path is updated.");
            Assert.IsEmpty(_results);
        }

        [UnityTest]
        public IEnumerator Trip_ends_as_target_lost_when_the_target_is_destroyed()
        {
            yield return StartMoving(() => ToTarget());

            Object.Destroy(_target.gameObject);
            yield return WaitForResult(timeout: 0.5f);

            AssertResult(DestinationResult.TargetLost);
            Assert.IsTrue(_results[0].IsTargetLost);
            Assert.IsFalse(_controller.IsActive);
        }

        [UnityTest]
        public IEnumerator Trip_ends_as_target_lost_when_a_moving_point_gives_null()
        {
            Vector3? point = TargetStart;
            yield return StartMoving(() => Trip(DestinationArgs.GoToApproximately(() => point)));

            point = null;
            yield return WaitForResult(timeout: 0.5f);

            AssertResult(DestinationResult.TargetLost);
        }

        [UnityTest]
        public IEnumerator Trip_goes_to_where_the_target_is_once_a_pause_is_released()
        {
            yield return StartMoving(() => ToTarget());

            var pause = _controller.Pause();
            var movedTo = new Vector3(0, 0, 10);
            _target.position = movedTo;
            yield return null;
            pause.Release();
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, movedTo), WithinDistance + DistanceTolerance);
        }

        // Baseline for the exact trips below: an approximate one goes as near as it can.
        [UnityTest]
        public IEnumerator Approximate_trip_to_a_target_out_of_reach_goes_as_near_as_it_can()
        {
            SetUp();
            _target.position = Island;
            yield return null;

            _controller.GoTo(ToTarget().Build());
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Greater(_character.position.x, 10f, "The character should have gone towards the target.");
        }

        [UnityTest]
        public IEnumerator Exact_trip_to_a_target_out_of_reach_is_inaccessible()
        {
            SetUp();
            _target.position = Island;
            yield return null;

            _controller.GoTo(ExactlyToTarget().Build());
            yield return WaitForResult(timeout: 0.5f);

            AssertResult(DestinationResult.Inaccessible);
        }

        [UnityTest]
        public IEnumerator Exact_trip_ends_when_the_target_goes_out_of_reach()
        {
            yield return StartMoving(() => ExactlyToTarget());

            _target.position = Island;
            yield return WaitForResult(timeout: 1f);

            AssertResult(DestinationResult.Inaccessible);
        }

        [UnityTest]
        public IEnumerator Exact_trip_follows_the_target_and_ends_within_the_distance()
        {
            yield return StartMoving(() => ExactlyToTarget());

            var movedTo = new Vector3(0, 0, 10);
            _target.position = movedTo;
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            AssertStoppedShortOf(movedTo);
        }

        // It used to be put on the location when it arrived, however far away it was.
        [UnityTest]
        public IEnumerator Exact_trip_to_a_fixed_location_ends_within_the_distance()
        {
            yield return StartMoving(() => Trip(DestinationArgs.GoToExactly(TargetStart)));

            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            AssertStoppedShortOf(TargetStart);
        }

        // The agent can't get nearer than these, so waiting for it to would never end the trip.
        [UnityTest]
        public IEnumerator Trip_within_no_distance_ends_as_near_as_the_agent_gets()
        {
            yield return StartMoving(() => Trip(DestinationArgs.GoToExactly(TargetStart)).WithinDistance(0f));

            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, TargetStart), DistanceTolerance);
        }

        [UnityTest]
        public IEnumerator Trip_within_less_than_the_stopping_distance_ends_where_the_agent_stops()
        {
            yield return StartMoving(() => Trip(DestinationArgs.GoToExactly(TargetStart)).WithinDistance(0.5f));
            _navMeshAgent.stoppingDistance = WithinDistance;

            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            AssertStoppedShortOf(TargetStart);
        }

        [UnityTest]
        public IEnumerator Exact_trip_carries_on_while_the_target_jumps()
        {
            yield return StartMoving(() => ExactlyToTarget());

            _target.position += new Vector3(0, 1.2f, 0);
            yield return Wait(RepathTime);

            Assert.IsEmpty(_results, "A target in mid-jump can still be reached.");
        }

        [UnityTest]
        public IEnumerator Exact_trip_ends_when_the_target_leaves_the_NavMesh()
        {
            yield return StartMoving(() => ExactlyToTarget());

            _target.position = OffTheNavMesh;
            yield return WaitForResult(timeout: 1f);

            AssertResult(DestinationResult.Inaccessible);
        }

        [UnityTest]
        public IEnumerator Approximate_trip_carries_on_while_the_target_is_off_the_NavMesh_for_a_while()
        {
            yield return StartMoving(() => ToTarget());

            _target.position = OffTheNavMesh;
            yield return Wait(RepathTime);
            Assert.IsEmpty(_results, "The trip should carry on to where the target last could be reached.");

            var movedTo = new Vector3(0, 0, 10);
            _target.position = movedTo;
            yield return WaitForResult();

            AssertResult(DestinationResult.Arrived);
            Assert.Less(Vector3.Distance(_character.position, movedTo), WithinDistance + DistanceTolerance);
        }

        [UnityTest]
        public IEnumerator Approximate_trip_is_inaccessible_when_the_target_stays_off_the_NavMesh()
        {
            yield return StartMoving(() => ToTarget());

            _target.position = OffTheNavMesh;
            yield return WaitForResult();

            AssertResult(DestinationResult.Inaccessible);
        }

        [Test]
        public void Null_targets_should_throw()
        {
            Assert.Throws<ArgumentNullException>(() => DestinationArgs.GoToExactly((Transform)null));
            Assert.Throws<ArgumentNullException>(() => DestinationArgs.GoToExactly((Func<Vector3?>)null));
            Assert.Throws<ArgumentNullException>(() => DestinationArgs.GoToApproximately((Transform)null));
            Assert.Throws<ArgumentNullException>(() => DestinationArgs.GoToApproximately((Func<Vector3?>)null));
        }

        IDestinationArgsBuilder ToTarget() => Trip(DestinationArgs.GoToApproximately(_target));

        IDestinationArgsBuilder ExactlyToTarget() => Trip(DestinationArgs.GoToExactly(_target));

        IDestinationArgsBuilder Trip(IDestinationArgsBuilder trip) =>
            trip.WithSpeed(Speed).WithinDistance(WithinDistance).Callback(_results.Add);

        IEnumerator StartMoving(Func<IDestinationArgsBuilder> trip)
        {
            SetUp();
            yield return null;

            _controller.GoTo(trip().Build());
            yield return WaitUntil(() => _controller.CurrentVelocity.magnitude > MovingSpeed);

            Assert.Greater(_controller.CurrentVelocity.magnitude, MovingSpeed, "Setup failed: the trip never set off.");
            Assert.IsEmpty(_results, "Setup failed: the trip has already ended.");
        }

        void SetUp()
        {
            _navMesh = TestNavMesh.Build(
                _created,
                TestNavMesh.Box(Vector3.zero, new Vector2(50, 50)),
                TestNavMesh.Box(Island, new Vector2(10, 10)));

            var destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            _controller = destination.DestinationController;
            _character = destination.transform;
            _navMeshAgent = destination.GetComponent<NavMeshAgent>();

            var target = new GameObject("Target");
            target.transform.position = TargetStart;
            _created.Add(target);
            _target = target.transform;
        }

        void AssertResult(DestinationResult expected)
        {
            Assert.AreEqual(1, _results.Count, "The request should be called back exactly once.");
            Assert.AreSame(expected, _results[0]);
        }

        void AssertStoppedShortOf(Vector3 location)
        {
            var distance = Vector3.Distance(_character.position, location);
            Assert.Less(distance, WithinDistance + DistanceTolerance);
            Assert.Greater(distance, WithinDistance / 2f, "The character should stop within the distance, not on it.");
        }

        float DistanceToTarget() => Vector3.Distance(_character.position, _target.position);

        IEnumerator WaitForResult(Action eachFrame = null, float timeout = Timeout) =>
            WaitUntil(() => _results.Count > 0, eachFrame, timeout);

        static IEnumerator Wait(float duration, Action eachFrame = null) =>
            WaitUntil(() => false, eachFrame, duration);

        // DestinationScript updates the controller.
        static IEnumerator WaitUntil(Func<bool> condition, Action eachFrame = null, float timeout = Timeout)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < timeout)
            {
                eachFrame?.Invoke();
                yield return null;
                elapsed += Time.deltaTime;
            }
        }
    }
}
