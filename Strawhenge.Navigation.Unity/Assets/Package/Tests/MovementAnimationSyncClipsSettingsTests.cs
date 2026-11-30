using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // MovementAnimationSyncScript without clips settings falls back to the reference clips' values, and says so.
    public class MovementAnimationSyncClipsSettingsTests
    {
        readonly List<Object> _created = new();

        FakeLogger _logger;
        Animator _animator;
        FakeMovementSource _source;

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
        public IEnumerator Without_clips_settings_it_warns_once_and_uses_the_defaults()
        {
            CreateCharacter(clipsSettings: null);
            _source.CurrentVelocity = new Vector3(0f, 0f, 1f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1, _logger.Warnings.Count, "A warning should say the clips settings aren't set.");
            Assert.AreEqual(
                1f / DefaultAnimationClipsSettings.WalkSpeed,
                _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id),
                0.02f,
                "The walk should play slower in proportion to the default walk clip speed.");
        }

        // Baseline for the test above.
        [UnityTest]
        public IEnumerator With_clips_settings_it_does_not_warn()
        {
            CreateCharacter(new FakeAnimationClipsSettings());
            yield return null;

            Assert.IsEmpty(_logger.Warnings);
        }

        void CreateCharacter(IAnimationClipsSettings clipsSettings)
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.Create();
            _created.Add(_animator.runtimeAnimatorController);

            var sourceScript = character.AddComponent<FakeMovementSourceScript>();
            _source = sourceScript.Source;
            _source.IsActive = true;

            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(sourceScript);

            _logger = new FakeLogger();
            var sync = character.AddComponent<MovementAnimationSyncScript>();
            sync.SetMovementSourceManager(manager);
            sync.SetLogger(_logger);

            if (clipsSettings != null)
                sync.SetClipsSettings(clipsSettings);

            character.SetActive(true);
        }
    }
}
