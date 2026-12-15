using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Restrictions;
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
    // MovementRestrictionsScript on a character with both Destination and Locomotion, read by its
    // LocomotionToggleScript: Disable turns Locomotion off and pauses a trip, Hold holds Locomotion and pauses a trip,
    // optionally with root motion, DisableManeuvers leaves both moving the character but without pivots, jumps or
    // landings, and each lasts until its restriction is released.
    public class MovementRestrictionsTests
    {
        const float SettleTime = 0.3f;
        const float Timeout = 10f;
        const float Speed = 3f;

        static readonly Vector3 Destination = new(10f, 0f, 0f);

        readonly List<Object> _created = new();
        readonly List<DestinationResult> _results = new();

        NavMeshDataInstance _navMesh;
        LocomotionScript _locomotion;
        DestinationController _destination;
        MovementRestrictionsScript _restrictionsScript;
        MovementRestrictions _restrictions;
        Animator _animator;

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
        public IEnumerator Disable_turns_locomotion_off_until_released()
        {
            yield return Create();
            Assert.IsTrue(_locomotion.enabled, "Setup failed: Locomotion should be on without a trip.");

            var disabled = _restrictions.Disable();
            Assert.IsTrue(_restrictions.IsDisabled);
            Assert.IsFalse(_locomotion.enabled, "Locomotion should be off while disabled.");

            disabled.Release();
            Assert.IsFalse(_restrictions.IsDisabled);
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be back on once released.");
        }

        [UnityTest]
        public IEnumerator Locomotion_stays_off_until_every_disable_is_released()
        {
            yield return Create();
            var changes = new List<bool>();
            _restrictions.DisabledChanged += changes.Add;

            var first = _restrictions.Disable();
            var second = _restrictions.Disable();

            first.Release();
            Assert.IsFalse(_locomotion.enabled, "Locomotion should stay off while another disable is held.");

            second.Release();
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be back on once both are released.");
            CollectionAssert.AreEqual(new[] { true, false }, changes, "DisabledChanged should be raised only on change.");
        }

        [UnityTest]
        public IEnumerator Disable_during_a_trip_pauses_it_and_keeps_locomotion_off()
        {
            yield return StartMoving();

            var disabled = _restrictions.Disable();
            Assert.IsTrue(_destination.IsPaused, "The trip should be paused while disabled.");
            Assert.IsFalse(_locomotion.enabled, "Locomotion should stay off while disabled, though the trip is paused.");
            yield return Wait(SettleTime);

            disabled.Release();
            Assert.IsFalse(_destination.IsPaused, "The trip should resume once released.");
            Assert.IsFalse(_locomotion.enabled, "Locomotion should be off while the trip carries on.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be on once the trip has ended.");
        }

        [UnityTest]
        public IEnumerator Hold_holds_locomotion_and_pauses_a_trip_until_released()
        {
            yield return StartMoving();
            var controller = _locomotion.LocomotionController;

            var held = _restrictions.Hold();
            Assert.IsTrue(controller.IsHeld, "Locomotion should be held.");
            Assert.IsTrue(_destination.IsPaused, "The trip should be paused while held.");
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be on (held) while the trip is paused.");
            yield return Wait(SettleTime);

            held.Release();
            Assert.IsFalse(controller.IsHeld, "Locomotion should no longer be held.");
            Assert.IsFalse(_destination.IsPaused, "The trip should resume once released.");

            yield return WaitUntil(() => _results.Count > 0);
            Assert.AreEqual(1, _results.Count, "The trip should be called back once.");
            Assert.AreSame(DestinationResult.Arrived, _results[0]);
        }

        [UnityTest]
        public IEnumerator Releasing_twice_does_nothing()
        {
            yield return Create();
            var controller = _locomotion.LocomotionController;

            var first = _restrictions.Hold();
            _restrictions.Hold();

            first.Release();
            first.Release();

            Assert.IsTrue(first.IsReleased);
            Assert.IsTrue(controller.IsHeld, "The other hold should still hold Locomotion.");
        }

        [UnityTest]
        public IEnumerator Root_motion_is_on_until_the_last_hold_asking_for_it_is_released()
        {
            yield return Create(animator: true);
            Assert.IsFalse(_animator.applyRootMotion, "Setup failed: root motion should start off.");

            var first = _restrictions.Hold(applyRootMotion: true);
            var second = _restrictions.Hold(applyRootMotion: true);
            var plain = _restrictions.Hold();
            Assert.IsTrue(_animator.applyRootMotion, "Root motion should be on.");

            first.Release();
            Assert.IsTrue(_animator.applyRootMotion, "Root motion should stay on while another hold asks for it.");

            second.Release();
            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off once no hold asks for it.");

            plain.Release();
        }

        // An emote that sets root motion itself, say: the restrictions didn't turn it on, so they don't turn it off.
        [UnityTest]
        public IEnumerator Root_motion_turned_on_elsewhere_is_left_on()
        {
            yield return Create(animator: true);
            _animator.applyRootMotion = true;

            var held = _restrictions.Hold(applyRootMotion: true);
            held.Release();

            Assert.IsTrue(_animator.applyRootMotion, "Root motion turned on elsewhere should stay on.");
        }

        [UnityTest]
        public IEnumerator Maneuvers_are_disabled_until_the_last_restriction_is_released()
        {
            yield return Create();
            var jumpBegan = false;
            _locomotion.LocomotionController.JumpBegan += () => jumpBegan = true;

            var first = _restrictions.DisableManeuvers();
            var second = _restrictions.DisableManeuvers();
            Assert.IsTrue(_restrictions.AreManeuversDisabled);
            Assert.IsTrue(_destination.AreManeuversDisabled, "Destination's maneuvers should be disabled too.");
            Assert.IsTrue(_locomotion.enabled, "Locomotion should stay on.");
            Assert.IsFalse(_locomotion.LocomotionController.IsHeld, "Locomotion shouldn't be held.");

            first.Release();
            first.Release();
            Assert.IsTrue(_restrictions.AreManeuversDisabled, "The other restriction should keep them disabled.");
            _locomotion.LocomotionController.Jump();
            yield return Wait(SettleTime);
            Assert.IsFalse(jumpBegan, "The character shouldn't jump while maneuvers are disabled.");

            second.Release();
            Assert.IsFalse(_restrictions.AreManeuversDisabled);
            Assert.IsFalse(_destination.AreManeuversDisabled);
            _locomotion.LocomotionController.Jump();
            yield return WaitUntil(() => jumpBegan);
            Assert.IsTrue(jumpBegan, "The character should jump again once released.");
        }

        [UnityTest]
        public IEnumerator Disabling_maneuvers_does_not_pause_a_trip()
        {
            yield return StartMoving();

            var restriction = _restrictions.DisableManeuvers();
            Assert.IsFalse(_destination.IsPaused, "The trip should carry on.");

            yield return WaitUntil(() => _results.Count > 0);
            CollectionAssert.AreEqual(new[] { DestinationResult.Arrived }, _results);
            restriction.Release();
        }

        [UnityTest]
        public IEnumerator Disabling_the_script_releases_every_restriction()
        {
            yield return Create(animator: true);
            var held = _restrictions.Hold(applyRootMotion: true);
            var disabled = _restrictions.Disable();
            var maneuversDisabled = _restrictions.DisableManeuvers();
            Assume(_locomotion.LocomotionController.IsHeld && !_locomotion.enabled, "restrictions should be in force");

            _restrictionsScript.enabled = false;

            Assert.IsTrue(held.IsReleased && disabled.IsReleased && maneuversDisabled.IsReleased, "Every restriction should be released.");
            Assert.IsFalse(_locomotion.LocomotionController.IsHeld, "Locomotion should no longer be held.");
            Assert.IsFalse(_restrictions.IsDisabled, "Nothing should be disabled any more.");
            Assert.IsFalse(_restrictions.AreManeuversDisabled, "Maneuvers should be back on.");
            Assert.IsTrue(_locomotion.enabled, "Locomotion should be back on.");
            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off.");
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

        IEnumerator Create(bool animator = false)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60f, 60f)));

            var toggle = NpcTestCharacter.Create(new Vector3(0f, 1.05f, 0f), _created, restrictions: true, animator);
            _locomotion = toggle.GetComponent<LocomotionScript>();
            _destination = toggle.GetComponent<DestinationScript>().DestinationController;
            _restrictionsScript = toggle.GetComponent<MovementRestrictionsScript>();
            _restrictions = _restrictionsScript.MovementRestrictions;
            _animator = toggle.GetComponent<Animator>();

            yield return Wait(SettleTime);
        }

        static void Assume(bool condition, string failure) =>
            Assert.IsTrue(condition, $"Setup failed: {failure}.");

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
    }
}