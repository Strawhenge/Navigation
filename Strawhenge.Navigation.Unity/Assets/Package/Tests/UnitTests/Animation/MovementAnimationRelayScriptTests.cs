using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // MovementAnimationSyncScript adds a MovementAnimationRelayScript to its Animator's GameObject and assigns
    // itself, so the Animator's state machine behaviours and animation events reach it wherever it is: here on a
    // child of the character's root beside the model's, as the character setup tool lays it out, or on the
    // Animator's GameObject.
    public class MovementAnimationRelayScriptTests
    {
        const int PivotId = 1;
        const int LandingId = 2;
        const int JumpId = 3;
        const string NotSetWarning = "'_animator' not set - locating in the character.";

        readonly List<Object> _created = new();

        GameObject _root;
        GameObject _model;
        Animator _animator;
        FakeMovementSource _source;
        PivotStateMachineBehaviour _pivot;
        LandingStateMachineBehaviour _landing;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // NUnit keeps the fixture between tests.
            _source = null;

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Adds_the_relay_to_the_Animator_and_assigns_itself()
        {
            var sync = CreateOnSibling(new FakeLogger());
            yield return null;

            var relay = _model.GetComponent<MovementAnimationRelayScript>();
            Assert.IsNotNull(relay, "The Animator's GameObject should have a MovementAnimationRelayScript.");
            Assert.IsTrue(relay.TryGetSync(out var assigned), "A sync script should be assigned.");
            Assert.AreSame(sync, assigned);
        }

        [UnityTest]
        public IEnumerator Finds_the_Animator_under_the_characters_root_if_not_set()
        {
            var logger = new FakeLogger();
            var sync = CreateOnSibling(logger, setAnimator: false);
            yield return null;

            var relay = _model.GetComponent<MovementAnimationRelayScript>();
            Assert.IsNotNull(relay, "The Animator's GameObject should have a MovementAnimationRelayScript.");
            Assert.IsTrue(relay.TryGetSync(out var assigned), "A sync script should be assigned.");
            Assert.AreSame(sync, assigned);
            CollectionAssert.AreEqual(new[] { NotSetWarning }, logger.Warnings);
        }

        // As before it could go elsewhere: the Animator beside it, found without a warning.
        [UnityTest]
        public IEnumerator Takes_the_Animator_on_its_own_GameObject_without_a_warning()
        {
            var logger = new FakeLogger();
            CreateOnAnimatorsGameObject(logger);
            yield return null;

            Assert.IsNotNull(
                _model.GetComponent<MovementAnimationRelayScript>(), "Setup failed: no MovementAnimationRelayScript.");
            Assert.IsEmpty(logger.Warnings);
        }

        [UnityTest]
        public IEnumerator Pivot_behaviour_reaches_it_through_the_relay()
        {
            CreateOnSibling(new FakeLogger());
            yield return null;

            _source.RequestPivot(PivotId);
            _pivot.OnStateEnter(_animator, default, 0);
            Assert.AreEqual(0, _source.CompletedPivots, "Setup failed: the pivot completed before it ended.");

            _pivot.OnStateMachineExit(_animator, 0);

            Assert.AreEqual(1, _source.CompletedPivots, "The pivot should complete when it ends.");
        }

        [UnityTest]
        public IEnumerator Landing_behaviour_reaches_it_through_the_relay()
        {
            CreateOnSibling(new FakeLogger());
            yield return null;

            _source.RequestLanding(LandingId);
            _landing.OnStateEnter(_animator, default, 0);
            _landing.OnStateMachineExit(_animator, 0);

            Assert.AreEqual(1, _source.CompletedLandings, "The landing should complete when it ends.");
        }

        [UnityTest]
        public IEnumerator Jump_launch_event_reaches_it_through_the_relay()
        {
            CreateOnSibling(new FakeLogger());
            yield return null;

            _source.RequestJumpTrigger(JumpId);
            Assert.AreEqual(0, _source.TriggeredJumps, "Setup failed: the jump launched before its event.");

            _model.GetComponent<MovementAnimationRelayScript>().OnJumpLaunch();

            Assert.AreEqual(1, _source.TriggeredJumps, "The jump should launch on its event.");
        }

        // An animation event calls its method on every component of the Animator's GameObject that has it, as
        // SendMessage does. The sync script there too mustn't launch the jump a second time.
        [UnityTest]
        public IEnumerator Jump_launch_event_launches_once_with_the_sync_script_on_the_Animators_GameObject()
        {
            CreateOnAnimatorsGameObject(new FakeLogger());
            yield return null;

            _source.RequestJumpTrigger(JumpId);
            _model.SendMessage(nameof(MovementAnimationRelayScript.OnJumpLaunch));

            Assert.AreEqual(1, _source.TriggeredJumps, "The jump should launch once.");
        }

        // Straight away, before any Update: deactivated and activated again within the frame is noticed too.
        // Pivot_behaviour_reaches_it_through_the_relay is the baseline (it doesn't complete before it ends).
        [UnityTest]
        public IEnumerator Deactivating_the_Animators_GameObject_completes_a_playing_pivot_straight_away()
        {
            CreateOnSibling(new FakeLogger());
            yield return null;

            _source.RequestPivot(PivotId);
            _pivot.OnStateEnter(_animator, default, 0);
            Assert.AreEqual(0, _source.CompletedPivots, "Setup failed: the pivot completed before it ended.");

            _model.SetActive(false);

            Assert.AreEqual(1, _source.CompletedPivots, "The pivot should complete as the Animator goes.");
        }

        [UnityTest]
        public IEnumerator A_second_sync_script_on_the_same_Animator_is_warned_about_and_the_first_keeps_it()
        {
            var first = CreateOnSibling(new FakeLogger());
            yield return null;

            var secondLogger = new FakeLogger();
            var secondObject = new GameObject("Second Navigation");
            secondObject.SetActive(false);
            secondObject.transform.SetParent(_root.transform, worldPositionStays: false);
            AddSync(secondObject, secondLogger, setAnimator: true);
            secondObject.SetActive(true);
            yield return null;

            var relay = _model.GetComponent<MovementAnimationRelayScript>();
            Assert.IsTrue(relay.TryGetSync(out var assigned), "A sync script should be assigned.");
            Assert.AreSame(first, assigned, "The first sync script should keep the Animator's events.");
            Assert.AreEqual(1, secondLogger.Warnings.Count, "The second sync script should warn.");
            StringAssert.StartsWith(
                "Another MovementAnimationSyncScript already drives Animator", secondLogger.Warnings[0]);
        }

        [UnityTest]
        public IEnumerator Turns_itself_off_without_an_Animator()
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);
            var logger = new FakeLogger(expectErrors: true);
            var sync = AddSync(character, logger, setAnimator: false);
            character.SetActive(true);
            yield return null;

            CollectionAssert.AreEqual(new[] { "'Animator' not found in the character - nothing will be animated." },
                logger.Errors);
            Assert.IsFalse(sync.enabled, "It should turn itself off.");
        }

        // Character (CharacterController motor) > Model (Animator), Navigation (movement source, manager, sync).
        MovementAnimationSyncScript CreateOnSibling(FakeLogger logger, bool setAnimator = true)
        {
            _root = new GameObject("Character");
            _root.SetActive(false);
            _created.Add(_root);

            // Adds the CharacterController it requires.
            _root.AddComponent<CharacterControllerMotorScript>();

            _model = new GameObject("Model");
            _model.transform.SetParent(_root.transform, worldPositionStays: false);
            AddAnimator(_model);

            var navigation = new GameObject("Navigation");
            navigation.transform.SetParent(_root.transform, worldPositionStays: false);
            var sync = AddSync(navigation, logger, setAnimator);

            _root.SetActive(true);
            return sync;
        }

        // The Animator, movement source, manager and sync script on one GameObject.
        void CreateOnAnimatorsGameObject(FakeLogger logger)
        {
            _model = new GameObject("Character");
            _model.SetActive(false);
            _created.Add(_model);

            AddAnimator(_model);
            AddSync(_model, logger, setAnimator: false);

            _model.SetActive(true);
        }

        void AddAnimator(GameObject obj)
        {
            _animator = obj.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.Create();
            _created.Add(_animator.runtimeAnimatorController);

            _pivot = ScriptableObject.CreateInstance<PivotStateMachineBehaviour>();
            _landing = ScriptableObject.CreateInstance<LandingStateMachineBehaviour>();
            _created.Add(_pivot);
            _created.Add(_landing);
        }

        MovementAnimationSyncScript AddSync(GameObject obj, FakeLogger logger, bool setAnimator)
        {
            var sourceScript = obj.AddComponent<FakeMovementSourceScript>();
            // The first sync script's source: the one the tests drive.
            _source ??= sourceScript.Source;
            sourceScript.Source.IsActive = true;

            var manager = obj.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(sourceScript);

            var sync = obj.AddComponent<MovementAnimationSyncScript>();
            sync.SetClipsSettings(new FakeAnimationClipsSettings());
            sync.SetMovementSourceManager(manager);
            sync.SetLogger(logger);

            if (setAnimator)
                sync.SetAnimator(_animator);

            return sync;
        }
    }
}