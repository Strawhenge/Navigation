using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Locomotion;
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
    // LocomotionToggleScript on a character with both Destination and Locomotion: Locomotion is the body whenever
    // Destination isn't moving the character (no trip, or a paused one), and holds a trip paused while airborne.
    public class LocomotionToggleTests
    {
        const float SettleTime = 0.3f;
        const float Timeout = 10f;
        const float Speed = 3f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Destination = new(10f, 0f, 0f);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        LocomotionScript _locomotion;
        DestinationController _destination;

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
        public IEnumerator Locomotion_is_on_without_a_trip_and_off_during_one()
        {
            yield return Create();
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be on without a trip.");

            GoTo();

            Assert.IsFalse(_locomotion.enabled, "Locomotion should be off during a trip.");
        }

        [UnityTest]
        public IEnumerator Locomotion_is_on_while_the_trip_is_paused_and_off_once_it_resumes()
        {
            yield return StartMoving();

            var pause = _destination.Pause();
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be on while the trip is paused.");
            yield return Wait(SettleTime);

            pause.Release();
            Assert.IsFalse(_locomotion.enabled, "Locomotion should be off once the trip resumes.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.Less(Flat(Destination - _locomotion.transform.position).magnitude, ArrivalTolerance);
        }

        [UnityTest]
        public IEnumerator Cancel_while_paused_leaves_locomotion_on()
        {
            yield return StartMoving();
            var pause = _destination.Pause();

            _destination.Cancel();
            Assert.IsTrue(_locomotion.enabled, "Locomotion should stay on once the trip has ended.");

            pause.Release();
            Assert.IsTrue(_locomotion.enabled, "Locomotion should stay on with no trip.");
        }

        // The trip's pause is released mid-air: it resumes only once Locomotion has landed the character.
        [UnityTest]
        public IEnumerator Trip_resumes_only_once_the_character_has_landed()
        {
            yield return StartMoving();
            var pause = _destination.Pause();
            var controller = _locomotion.LocomotionController;

            controller.Warp(_locomotion.transform.position + Vector3.up * 5f);
            yield return WaitUntil(() => controller.IsAirborne);
            Assert.IsTrue(controller.IsAirborne, "Setup failed: the character never went airborne.");

            pause.Release();
            Assert.IsTrue(_destination.IsPaused, "The trip shouldn't resume in the air.");
            Assert.IsTrue(_locomotion.enabled, "Locomotion should stay on in the air.");

            var resumedInTheAir = false;
            yield return WaitUntil(() =>
            {
                if (!_destination.IsPaused && controller.IsAirborne)
                    resumedInTheAir = true;

                return !_destination.IsPaused;
            });

            Assert.IsFalse(_destination.IsPaused, "The trip should resume once the character has landed.");
            Assert.IsFalse(resumedInTheAir, "The trip resumed before the character landed.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
        }

        [UnityTest]
        public IEnumerator Trip_requested_in_the_air_starts_once_the_character_has_landed()
        {
            yield return Create();
            var controller = _locomotion.LocomotionController;
            controller.Warp(_locomotion.transform.position + Vector3.up * 5f);
            yield return WaitUntil(() => controller.IsAirborne);
            Assert.IsTrue(controller.IsAirborne, "Setup failed: the character never went airborne.");

            GoTo();
            Assert.IsTrue(_destination.IsPaused, "The trip should wait for the landing.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
        }

        // A warp isn't a pause, so Locomotion isn't turned on and off for it. Only counted while the trip is in
        // progress: arriving ends it (Deactivated, before the callback), which rightly turns Locomotion on.
        [UnityTest]
        public IEnumerator Warp_mid_trip_does_not_turn_locomotion_on()
        {
            yield return StartMoving();
            var turnedOnMidTrip = 0;
            _locomotion.LocomotionController.IsActiveChanged += isActive =>
            {
                if (isActive && _destination.IsActive)
                    turnedOnMidTrip++;
            };

            _destination.Warp(new Vector3(0f, 1f, 5f));
            yield return WaitUntil(() => _results.Count > 0);

            Assert.AreEqual(0, turnedOnMidTrip, "Locomotion was turned on for a warp.");
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be back on once the trip has ended.");
        }

        IEnumerator StartMoving()
        {
            yield return Create();
            GoTo();
            yield return WaitUntil(() => _locomotion.transform.position.x > 1f);
            Assert.Greater(_locomotion.transform.position.x, 1f, "Setup failed: the character never set off.");
        }

        void GoTo() =>
            _destination.GoTo(DestinationArgs
                .GoToExactly(Destination)
                .WithSpeed(Speed)
                .Callback(result => _results.Add(result))
                .Build());

        IEnumerator Create()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60f, 60f)));

            var toggle = NpcTestCharacter.Create(new Vector3(0f, 1.05f, 0f), _created);
            _locomotion = toggle.GetComponent<LocomotionScript>();
            _destination = toggle.GetComponent<DestinationScript>().DestinationController;

            yield return Wait(SettleTime);
        }

        static IEnumerator Wait(float seconds)
        {
            var elapsed = 0f;

            while (elapsed < seconds)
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

        static Vector3 Flat(Vector3 vector) => new(vector.x, 0f, vector.z);
    }
}
