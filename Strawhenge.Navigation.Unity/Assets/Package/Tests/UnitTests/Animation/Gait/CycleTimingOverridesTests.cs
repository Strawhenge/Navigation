using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers;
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
    // An AnimatorOverrideController shares its base controller's behaviours, so the character's clips settings can set
    // the strafe phase shift and the cycle offset after each pivot instead. The behaviours find them through the
    // MovementAnimationSyncScript beside the Animator. Without one, or without a value, they use their own (see
    // CycleSyncTests and LocomotionCycleOffsetTests). The tests call the behaviours themselves, as those do.
    public class CycleTimingOverridesTests
    {
        const float Tolerance = 0.0001f;
        const int PivotId = 1;
        const int LeftFootPlantedPivotId = 7;

        readonly List<Object> _created = new();

        Animator _animator;
        FakeMovementSource _source;
        FakeAnimationClipsSettings _clipsSettings;
        MovementAnimationSyncScript _sync;
        PivotStateMachineBehaviour _pivot;
        LocomotionCycleOffsetStateMachineBehaviour _cycleOffset;
        CycleSyncStateMachineBehaviour _cycleSync;

        [UnitySetUp]
        public IEnumerator SetUp()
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

            _clipsSettings = new FakeAnimationClipsSettings();
            _sync = character.AddComponent<MovementAnimationSyncScript>();
            _sync.SetClipsSettings(_clipsSettings);
            _sync.SetMovementSourceManager(manager);
            _sync.SetLogger(new FakeLogger());

            _pivot = CreateBehaviour<PivotStateMachineBehaviour>();
            _cycleOffset = CreateBehaviour<LocomotionCycleOffsetStateMachineBehaviour>();
            _cycleSync = CreateBehaviour<CycleSyncStateMachineBehaviour>();

            character.SetActive(true);

            // A new cache reads its entries on first use; make sure an earlier test's cache version can't hide them.
            ProfileCacheVersion.Invalidate();

            yield return null;
        }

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

        [Test]
        public void Locomotion_uses_the_clips_settings_strafe_phase_shift()
        {
            _clipsSettings.StrafePhaseShift = -0.1f;
            _cycleSync.Set(CycleSyncState.Locomotion, phaseShift: -0.27f);
            SetFloat(AnimatorParameters.LocomotionCycleOffset, 0.4f);

            _cycleSync.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.3f, GetFloat(AnimatorParameters.StrafeCycleOffset), Tolerance);
        }

        // The phase shift is the Locomotion side's; the Strafing side takes the opposite.
        [Test]
        public void Strafing_uses_the_clips_settings_strafe_phase_shift_negated()
        {
            _clipsSettings.StrafePhaseShift = -0.1f;
            _cycleSync.Set(CycleSyncState.Strafing, phaseShift: 0.27f);
            SetFloat(AnimatorParameters.StrafeCycleOffset, 0.4f);

            _cycleSync.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.5f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        [Test]
        public void Without_a_strafe_phase_shift_in_the_clips_settings_the_behaviours_own_is_used()
        {
            _cycleSync.Set(CycleSyncState.Locomotion, phaseShift: -0.27f);
            SetFloat(AnimatorParameters.LocomotionCycleOffset, 0.4f);

            _cycleSync.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.13f, GetFloat(AnimatorParameters.StrafeCycleOffset), Tolerance);
        }

        [Test]
        public void Pivot_playing_uses_its_cycle_offset_from_the_clips_settings()
        {
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(PivotId, 0.6f));
            _cycleOffset.SetCycleOffset(0.2f);
            PlayPivot(new FootVariantId(PivotId));

            _cycleOffset.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.6f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        // Each foot's version is its own pivot asset, with its own entry.
        [Test]
        public void Left_foot_version_playing_uses_its_own_cycle_offset()
        {
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(PivotId, 0.6f));
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(LeftFootPlantedPivotId, 0.1f));
            _sync.SetRightFootPlanted(false);
            PlayPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));

            _cycleOffset.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.1f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        [Test]
        public void Pivot_without_an_entry_uses_the_behaviours_own_cycle_offset()
        {
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(LeftFootPlantedPivotId, 0.1f));
            _cycleOffset.SetCycleOffset(0.2f);
            PlayPivot(new FootVariantId(PivotId));

            _cycleOffset.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.2f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        // A state that isn't a pivot can use the behaviour too.
        [Test]
        public void Without_a_pivot_playing_the_behaviours_own_cycle_offset_is_used()
        {
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(PivotId, 0.6f));
            _cycleOffset.SetCycleOffset(0.2f);

            _cycleOffset.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.2f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        [Test]
        public void Once_the_pivot_ends_the_behaviours_own_cycle_offset_is_used()
        {
            _clipsSettings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(PivotId, 0.6f));
            _cycleOffset.SetCycleOffset(0.2f);
            PlayPivot(new FootVariantId(PivotId));
            _pivot.OnStateMachineExit(_animator, 0);

            _cycleOffset.OnStateUpdate(_animator, default, 0);

            Assert.AreEqual(0.2f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        // Requests the pivot and plays the Animator's part in starting it.
        void PlayPivot(FootVariantId pivot)
        {
            _source.RequestPivot(pivot);
            _pivot.OnStateEnter(_animator, default, 0);
            Assert.IsNotNull(_sync.PlayingPivotId, "Setup failed: the pivot should be playing.");
        }

        T CreateBehaviour<T>() where T : StateMachineBehaviour
        {
            var behaviour = ScriptableObject.CreateInstance<T>();
            _created.Add(behaviour);
            return behaviour;
        }

        void SetFloat(Strawhenge.Common.Unity.Animation.AnimatorParameter parameter, float value) =>
            _animator.SetFloat(parameter.Id, value);

        float GetFloat(Strawhenge.Common.Unity.Animation.AnimatorParameter parameter) => _animator.GetFloat(parameter.Id);
    }
}
