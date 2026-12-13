using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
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
    // MovementAnimationSyncScript sets 'Strafe Legs' from the strafing direction (StrafeLegs), at the clips settings'
    // angles, so a Strafing tree split into forward-legs and backward-legs clips never blends the two for long.
    public class MovementAnimationSyncStrafeLegsTests
    {
        const float Speed = 3f;
        const float Tolerance = 0.01f;

        readonly List<Object> _created = new();

        Animator _animator;
        MovementAnimationSyncScript _sync;
        FakeMovementSource _source;
        FakeAnimationClipsSettings _clipsSettings;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Strafing_right_keeps_the_forward_legs()
        {
            CreateCharacter();

            yield return Strafe(new Vector3(1f, 0f, 0f));

            Assert.AreEqual(0f, StrafeLegs, Tolerance);
        }

        [UnityTest]
        public IEnumerator Strafing_back_right_changes_to_the_backward_legs()
        {
            CreateCharacter();

            yield return Strafe(new Vector3(1f, 0f, -1f));

            Assert.AreEqual(1f, StrafeLegs, Tolerance);
        }

        [UnityTest]
        public IEnumerator Strafing_back_left_changes_to_the_backward_legs()
        {
            CreateCharacter();

            yield return Strafe(new Vector3(-1f, 0f, -1f));

            Assert.AreEqual(1f, StrafeLegs, Tolerance);
        }

        [UnityTest]
        public IEnumerator Uses_the_clips_settings_angles()
        {
            CreateCharacter();
            _clipsSettings.StrafeBackwardLegsAngle = 80f;
            _clipsSettings.StrafeForwardLegsAngle = 70f;

            yield return Strafe(new Vector3(1f, 0f, 0f));

            Assert.AreEqual(1f, StrafeLegs, Tolerance);
        }

        [UnityTest]
        public IEnumerator Cross_fades_over_the_blend_time_while_strafing()
        {
            CreateCharacter(blendTime: 10f);

            yield return Strafe(new Vector3(0f, 0f, -1f));

            Assert.That(StrafeLegs, Is.GreaterThan(0f).And.LessThan(0.2f));
        }

        // Strafing isn't playing, so there's nothing to cross-fade: switching strafe on starts with the legs for the
        // direction.
        [UnityTest]
        public IEnumerator Goes_straight_to_the_legs_while_not_strafing()
        {
            CreateCharacter(blendTime: 10f);

            yield return Move(new Vector3(0f, 0f, -1f), strafe: false);

            Assert.AreEqual(1f, StrafeLegs, Tolerance);
        }

        [UnityTest]
        public IEnumerator A_controller_without_Strafe_Legs_is_left_without_it()
        {
            CreateCharacter(controller: TestAnimatorController.CreateWithoutStrafeLegs());

            yield return Strafe(new Vector3(0f, 0f, -1f));

            Assert.AreEqual(
                Speed,
                new Vector2(
                    _animator.GetFloat(AnimatorParameters.StrafeX.Id),
                    _animator.GetFloat(AnimatorParameters.StrafeY.Id)).magnitude,
                0.1f,
                "Setup failed: the other parameters should still be set.");
            LogAssert.NoUnexpectedReceived();
        }

        float StrafeLegs => _animator.GetFloat(AnimatorParameters.StrafeLegs.Id);

        IEnumerator Strafe(Vector3 direction) => Move(direction, strafe: true);

        IEnumerator Move(Vector3 direction, bool strafe)
        {
            _source.IsStrafing = strafe;
            _source.CurrentVelocity = direction.normalized * Speed;
            yield return new WaitForSeconds(0.75f);
        }

        void CreateCharacter(RuntimeAnimatorController controller = null, float? blendTime = null)
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            if (controller == null)
                controller = TestAnimatorController.Create();

            _created.Add(controller);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = controller;

            var sourceScript = character.AddComponent<FakeMovementSourceScript>();
            _source = sourceScript.Source;
            _source.IsActive = true;

            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(sourceScript);

            _clipsSettings = new FakeAnimationClipsSettings();
            _sync = character.AddComponent<MovementAnimationSyncScript>();
            _sync.SetMovementSourceManager(manager);
            _sync.SetLogger(new FakeLogger());
            _sync.SetClipsSettings(_clipsSettings);

            if (blendTime is float time)
                _sync.SetStrafeLegsBlendTime(time);

            character.SetActive(true);
        }
    }
}
