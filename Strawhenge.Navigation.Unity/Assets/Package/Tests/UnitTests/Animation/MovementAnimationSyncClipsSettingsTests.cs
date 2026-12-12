using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver;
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
    // MovementAnimationSyncScript takes its clips settings from the scene's AnimationClipsSettingsResolverScript, by
    // its Animator's controller: the one it starts with and any swapped in. Settings set in code come first; without
    // either it falls back to the reference clips' values, and says so. Seen through Move Animation Speed, which is
    // the speed over the clips settings' walk speed while slower than it.
    public class MovementAnimationSyncClipsSettingsTests
    {
        const float Speed = 1f;
        const float Tolerance = 0.02f;

        readonly List<Object> _created = new();

        FakeLogger _logger;
        Animator _animator;
        MovementAnimationSyncScript _sync;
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

            // Destroy is deferred to the end of the frame; wait so the next test starts clean (and the resolver is no
            // longer Current).
            yield return null;
        }

        [UnityTest]
        public IEnumerator Without_a_resolver_it_warns_once_and_uses_the_defaults()
        {
            CreateCharacter();
            yield return WalkForAWhile();

            Assert.AreEqual(1, _logger.Warnings.Count, "A warning should say there are no clips settings.");
            AssertWalkSpeed(DefaultAnimationClipsSettings.WalkSpeed, "The default walk clip speed should be used.");
        }

        [UnityTest]
        public IEnumerator Uses_the_resolvers_settings_for_the_controller_it_starts_with()
        {
            var controller = CreateController();
            CreateResolver().Register(controller, Settings(walkSpeed: 2f));

            CreateCharacter(controller);
            yield return WalkForAWhile();

            Assert.IsEmpty(_logger.Warnings);
            AssertWalkSpeed(2f, "The resolver's settings for the controller should be used.");
        }

        // Every Awake and OnEnable runs before any Start, so the resolver can come after the character.
        [UnityTest]
        public IEnumerator Uses_a_resolver_enabled_after_the_characters_Awake_but_before_its_Start()
        {
            var controller = CreateController();
            var character = CreateCharacter(controller, activate: false);
            var resolverObject = new GameObject("Resolver");
            resolverObject.SetActive(false);
            _created.Add(resolverObject);
            var resolver = resolverObject.AddComponent<AnimationClipsSettingsResolverScript>();
            resolver.SetLogger(new FakeLogger());
            resolver.Register(controller, Settings(walkSpeed: 2f));

            character.SetActive(true);
            resolverObject.SetActive(true);
            yield return WalkForAWhile();

            Assert.IsEmpty(_logger.Warnings);
            AssertWalkSpeed(2f, "The resolver enabled before Start should be used.");
        }

        [UnityTest]
        public IEnumerator A_controller_swapped_in_gets_its_own_settings()
        {
            var controller = CreateController();
            var swapped = CreateController();
            var resolver = CreateResolver();
            resolver.Register(controller, Settings(walkSpeed: 2f));
            resolver.Register(swapped, Settings(walkSpeed: 4f));
            CreateCharacter(controller);
            yield return WalkForAWhile();
            AssertWalkSpeed(2f, "Setup failed: the starting controller's settings should be used.");

            _animator.runtimeAnimatorController = swapped;
            yield return WalkForAWhile();

            Assert.IsEmpty(_logger.Warnings);
            AssertWalkSpeed(4f, "The swapped-in controller's settings should be used.");
        }

        [UnityTest]
        public IEnumerator A_swap_after_Update_takes_effect_in_the_same_LateUpdate()
        {
            // The swap resets the Animator's parameters, so Move Speed starts again from 0. With walk speeds this high
            // it stays below the slowest walk whatever it is, so Move Animation Speed is each controller's minimum walk
            // playback speed.
            var controller = CreateController();
            var swapped = CreateController();
            var resolver = CreateResolver();
            resolver.Register(
                controller,
                new FakeAnimationClipsSettings { WalkSpeed = 100f, MinimumWalkPlaybackSpeed = 0.2f });
            resolver.Register(
                swapped,
                new FakeAnimationClipsSettings { WalkSpeed = 100f, MinimumWalkPlaybackSpeed = 0.5f });
            CreateCharacter(controller);
            yield return WalkForAWhile();
            Assert.AreEqual(
                0.2f,
                _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id),
                0.001f,
                "Setup failed: the starting controller's settings should be used.");

            // Coroutines resume after Update, so this is between this frame's Update and its LateUpdate.
            _animator.runtimeAnimatorController = swapped;
            yield return null;

            Assert.AreEqual(
                0.5f,
                _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id),
                0.001f,
                "The LateUpdate straight after the swap should use the new controller's settings.");
        }

        [UnityTest]
        public IEnumerator A_controller_swapped_in_without_settings_uses_the_defaults_and_warns_once()
        {
            var controller = CreateController();
            var unmapped = CreateController();
            CreateResolver().Register(controller, Settings(walkSpeed: 2f));
            CreateCharacter(controller);
            yield return WalkForAWhile();

            _animator.runtimeAnimatorController = unmapped;
            yield return WalkForAWhile();
            _animator.runtimeAnimatorController = controller;
            yield return null;
            _animator.runtimeAnimatorController = unmapped;
            yield return WalkForAWhile();

            Assert.AreEqual(1, _logger.Warnings.Count, "One warning should say the controller has no clips settings.");
            AssertWalkSpeed(DefaultAnimationClipsSettings.WalkSpeed, "The default walk clip speed should be used.");
        }

        [UnityTest]
        public IEnumerator Settings_set_in_code_come_before_the_resolvers()
        {
            var controller = CreateController();
            CreateResolver().Register(controller, Settings(walkSpeed: 2f));
            CreateCharacter(controller);
            yield return WalkForAWhile();

            _sync.SetClipsSettings(Settings(walkSpeed: 4f));
            yield return WalkForAWhile();

            AssertWalkSpeed(4f, "The settings set in code should be used.");
        }

        [UnityTest]
        public IEnumerator Clearing_settings_set_in_code_goes_back_to_the_resolvers()
        {
            var controller = CreateController();
            CreateResolver().Register(controller, Settings(walkSpeed: 2f));
            CreateCharacter(controller, Settings(walkSpeed: 4f));
            yield return WalkForAWhile();
            AssertWalkSpeed(4f, "Setup failed: the settings set in code should be used.");

            _sync.ClearClipsSettings();
            yield return WalkForAWhile();

            AssertWalkSpeed(2f, "The resolver's settings should be used again.");
        }

        [UnityTest]
        public IEnumerator Cycle_timing_follows_a_swapped_in_controllers_settings()
        {
            var controller = CreateController();
            var swapped = CreateController();
            var resolver = CreateResolver();
            resolver.Register(controller, Settings(walkSpeed: 2f));
            resolver.Register(swapped, new FakeAnimationClipsSettings { StrafePhaseShift = 0.3f });
            CreateCharacter(controller);
            yield return null;
            Assert.IsNull(_sync.StrafePhaseShift, "Setup failed: the starting controller's settings have none.");

            _animator.runtimeAnimatorController = swapped;
            yield return null;

            Assert.AreEqual(0.3f, _sync.StrafePhaseShift);
        }

        IEnumerator WalkForAWhile()
        {
            _source.CurrentVelocity = new Vector3(0f, 0f, Speed);
            yield return new WaitForSeconds(0.5f);
        }

        void AssertWalkSpeed(float walkSpeed, string message) =>
            Assert.AreEqual(
                Speed / walkSpeed,
                _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id),
                Tolerance,
                message);

        static FakeAnimationClipsSettings Settings(float walkSpeed) => new()
        {
            WalkSpeed = walkSpeed,

            // Low enough not to clamp the speeds these tests walk at.
            MinimumWalkPlaybackSpeed = 0.01f
        };

        RuntimeAnimatorController CreateController()
        {
            var controller = TestAnimatorController.Create();
            _created.Add(controller);
            return controller;
        }

        AnimationClipsSettingsResolverScript CreateResolver()
        {
            var resolverObject = new GameObject("Resolver");
            resolverObject.SetActive(false);
            _created.Add(resolverObject);

            var resolver = resolverObject.AddComponent<AnimationClipsSettingsResolverScript>();
            resolver.SetLogger(new FakeLogger());

            resolverObject.SetActive(true);
            return resolver;
        }

        GameObject CreateCharacter(
            RuntimeAnimatorController controller = null,
            IAnimationClipsSettings clipsSettings = null,
            bool activate = true)
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = controller != null ? controller : CreateController();

            var sourceScript = character.AddComponent<FakeMovementSourceScript>();
            _source = sourceScript.Source;
            _source.IsActive = true;

            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(sourceScript);

            _logger = new FakeLogger();
            _sync = character.AddComponent<MovementAnimationSyncScript>();
            _sync.SetMovementSourceManager(manager);
            _sync.SetLogger(_logger);

            if (clipsSettings != null)
                _sync.SetClipsSettings(clipsSettings);

            if (activate)
                character.SetActive(true);

            return character;
        }
    }
}
