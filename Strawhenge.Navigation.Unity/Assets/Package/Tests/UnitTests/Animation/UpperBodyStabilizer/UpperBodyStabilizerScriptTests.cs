using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.UpperBodyStabilizer;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The spine is turned against the pelvis' swing while an upper body layer plays something. The test Animator
    // animates no bones, so the tests pose the hips themselves, and the spine is only ever turned by the script. They
    // carry on after Update and before LateUpdate, so a pose set is seen by the script in the same frame.
    public class UpperBodyStabilizerScriptTests
    {
        // So long that the average stays where the pelvis started: the whole swing is then taken out.
        const float LongSmoothingTime = 10000f;

        const float Tolerance = 0.5f;

        static readonly Quaternion Swing = Quaternion.Euler(0f, 0f, 30f);

        readonly List<Object> _created = new();

        FakeLogger _logger;
        Animator _animator;
        Transform _hips;
        Transform _spine;

        [SetUp]
        public void SetUp() => _logger = new FakeLogger();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Leaves_the_spine_while_the_layer_plays_nothing()
        {
            CreateCharacter();
            yield return Settle();

            _hips.localRotation = Swing;
            yield return null;

            AssertRotation(Swing, _spine.rotation, "The spine should turn with the hips.");
        }

        [UnityTest]
        public IEnumerator Keeps_the_spine_steady_while_the_layer_plays()
        {
            CreateCharacter();
            yield return PlayUpperBody();

            _hips.localRotation = Swing;
            yield return null;

            AssertRotation(Quaternion.identity, _spine.rotation, "The spine should stay where it was.");
            AssertRotation(Swing, _hips.rotation, "The hips shouldn't be changed.");
        }

        [UnityTest]
        public IEnumerator Takes_out_as_much_of_the_swing_as_its_strength()
        {
            CreateCharacter(strength: 0.5f);
            yield return PlayUpperBody();

            _hips.localRotation = Swing;
            yield return null;

            AssertRotation(
                Quaternion.Slerp(Quaternion.identity, Swing, 0.5f), _spine.rotation, "Half the swing should be left.");
        }

        [UnityTest]
        public IEnumerator Turns_with_the_character()
        {
            CreateCharacter();
            yield return PlayUpperBody();

            var turn = Quaternion.Euler(0f, 90f, 0f);
            _animator.transform.rotation = turn;
            yield return null;

            AssertRotation(turn, _spine.rotation, "The character turning isn't swing.");
        }

        // Nothing animates the spine here, as while the Animator is culled, so each frame starts from the last one's.
        [UnityTest]
        public IEnumerator Does_not_add_up_while_the_spine_is_not_animated()
        {
            CreateCharacter();
            yield return PlayUpperBody();

            _hips.localRotation = Swing;

            for (var i = 0; i < 10; i++)
                yield return null;

            AssertRotation(Quaternion.identity, _spine.rotation, "The same correction should be applied each frame.");
        }

        [UnityTest]
        public IEnumerator Puts_the_spine_back_when_the_layer_stops()
        {
            CreateCharacter();
            yield return PlayUpperBody();

            _hips.localRotation = Swing;
            yield return null;
            Assume.That(
                Quaternion.Angle(Quaternion.identity, _spine.rotation),
                Is.LessThan(Tolerance),
                "Setup failed: the spine should be steadied.");

            _animator.Play(TestAnimatorController.UpperBodyDefaultState, TestAnimatorController.UpperBodyLayerIndex);
            yield return Settle();

            AssertRotation(Swing, _spine.rotation, "The spine should turn with the hips again.");
        }

        // Something else poses the skeleton then, e.g. a ragdoll.
        [UnityTest]
        public IEnumerator Leaves_the_spine_while_the_Animator_is_off()
        {
            CreateCharacter();
            yield return PlayUpperBody();

            _animator.enabled = false;
            _hips.localRotation = Swing;
            yield return null;

            AssertRotation(Swing, _spine.rotation, "The spine should be left alone.");
        }

        [UnityTest]
        public IEnumerator Warns_once_about_a_layer_the_controller_does_not_have()
        {
            CreateCharacter(layerNames: new[] { "Missing", TestAnimatorController.UpperBodyLayer });
            yield return PlayUpperBody();

            Assert.AreEqual(1, _logger.Warnings.Count);
            StringAssert.Contains("'Missing'", _logger.Warnings[0]);

            _hips.localRotation = Swing;
            yield return null;

            AssertRotation(Quaternion.identity, _spine.rotation, "The other layer should still be steadied.");
        }

        [UnityTest]
        public IEnumerator Warns_and_turns_itself_off_without_layers()
        {
            var script = CreateCharacter(layerNames: new string[0]);
            yield return null;

            Assert.IsFalse(script.enabled);
            Assert.AreEqual(1, _logger.Warnings.Count);
        }

        [UnityTest]
        public IEnumerator Warns_and_turns_itself_off_without_humanoid_bones()
        {
            var script = CreateCharacter(setBones: false);
            yield return null;

            Assert.IsFalse(script.enabled);
            Assert.AreEqual(1, _logger.Warnings.Count);
        }

        UpperBodyStabilizerScript CreateCharacter(
            float strength = 1f,
            string[] layerNames = null,
            bool setBones = true)
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            _hips = CreateBone("Hips", character.transform);
            _spine = CreateBone("Spine", _hips);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.CreateWithUpperBodyLayer();
            _created.Add(_animator.runtimeAnimatorController);

            var script = character.AddComponent<UpperBodyStabilizerScript>();
            script.SetLogger(_logger);
            script.SetAnimator(_animator);
            script.SetLayers(new FakeAnimatorLayerList(layerNames ?? new[] { TestAnimatorController.UpperBodyLayer }));
            script.SetStabilization(strength, LongSmoothingTime);

            if (setBones)
                script.SetBones(_hips, _spine);

            character.SetActive(true);
            return script;
        }

        static Transform CreateBone(string name, Transform parent)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, worldPositionStays: false);
            return bone;
        }

        IEnumerator PlayUpperBody()
        {
            yield return Settle();
            _animator.Play(TestAnimatorController.UpperBodyState, TestAnimatorController.UpperBodyLayerIndex);
            yield return Settle();

            Assume.That(
                _animator.GetCurrentAnimatorClipInfoCount(TestAnimatorController.UpperBodyLayerIndex),
                Is.GreaterThan(0),
                "Setup failed: the upper body layer should be playing its clip.");
        }

        // Long enough for the Animator to start, or to change state, and for the script to see it.
        static IEnumerator Settle()
        {
            for (var i = 0; i < 3; i++)
                yield return null;
        }

        static void AssertRotation(Quaternion expected, Quaternion actual, string message) =>
            Assert.Less(
                Quaternion.Angle(expected, actual),
                Tolerance,
                $"{message} Expected {expected.eulerAngles} but was {actual.eulerAngles}.");
    }
}
