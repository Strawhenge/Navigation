using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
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
    // When another movement source takes over, everything MovementAnimationSyncScript set on the Animator for
    // the old one must be dropped: the old source has stopped waiting for it. A pivot or landing that had
    // already started used to keep going: a pivot left root motion on, and when either ended it completed
    // the new source's pivot or landing instead.
    // The Animator plays TestAnimatorController, which has the parameters but no pivot or landing states, so
    // the tests play its part by calling the pivot and landing behaviours themselves, with the Animator: they find
    // the MovementAnimationSyncScript beside it, as in a scene. It has no transitions either, so nothing consumes
    // a trigger: one stays set until MovementAnimationSyncScript resets it.
    public class MovementAnimationSyncTests
    {
        const int PivotId = 1;
        const int LandingId = 2;
        const int LeftFootPlantedPivotId = 7;
        const int JumpId = 3;
        const int LeftFootPlantedJumpId = 4;

        readonly List<Object> _created = new();

        Animator _animator;
        FakeMovementSource _first;
        FakeMovementSource _second;
        PivotStateMachineBehaviour _pivot;
        LandingStateMachineBehaviour _landing;
        MovementSourceManagerScript _manager;
        FakeLogger _logger;
        MovementAnimationSyncScript _sync;
        FakeAnimationClipsSettings _clipsSettings;
        int _activeSourceChangedCount;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.Create();
            _created.Add(_animator.runtimeAnimatorController);

            var first = character.AddComponent<FakeMovementSourceScript>();
            var second = character.AddComponent<FakeMovementSourceScript>();
            _first = first.Source;
            _second = second.Source;
            _first.IsActive = true;

            _manager = character.AddComponent<MovementSourceManagerScript>();
            _manager.SetMovementSources(first, second);

            _pivot = ScriptableObject.CreateInstance<PivotStateMachineBehaviour>();
            _landing = ScriptableObject.CreateInstance<LandingStateMachineBehaviour>();
            _created.Add(_pivot);
            _created.Add(_landing);

            _logger = new FakeLogger();
            _sync = character.AddComponent<MovementAnimationSyncScript>();
            _clipsSettings = new FakeAnimationClipsSettings();
            _sync.SetClipsSettings(_clipsSettings);
            _sync.SetMovementSourceManager(_manager);
            _sync.SetLogger(_logger);

            character.SetActive(true);
            _manager.ActiveSourceChanged += () => _activeSourceChangedCount++;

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
            _activeSourceChangedCount = 0;

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        // Baseline for the tests below.
        [Test]
        public void Pivot_completes_on_the_source_that_requested_it()
        {
            _first.RequestPivot(PivotId);
            Assert.IsTrue(_animator.applyRootMotion, "Setup failed: root motion should be on for the pivot.");

            StartPivot();
            EndPivot();

            Assert.AreEqual(1, _first.CompletedPivots, "The pivot should complete on the source that requested it.");
            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off once the pivot ends.");
        }

        // Baseline for the tests below.
        [Test]
        public void Landing_completes_on_the_source_that_requested_it()
        {
            _first.RequestLanding(LandingId);
            StartLanding();
            EndLanding();

            Assert.AreEqual(1, _first.CompletedLandings, "The landing should complete on the source that requested it.");
        }

        [UnityTest]
        public IEnumerator Pivot_not_started_is_dropped_when_the_source_changes()
        {
            _first.RequestPivot(PivotId);
            SwitchToSecondSource();

            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off once the source changes.");

            // Past MovementAnimationSyncScript's start timeout, which would otherwise complete it.
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(0, _second.CompletedPivots, "The old source's pivot shouldn't complete on the new source.");
        }

        [Test]
        public void Started_pivot_is_dropped_when_the_source_changes()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            SwitchToSecondSource();

            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off once the source changes.");
        }

        [Test]
        public void Started_pivot_ending_after_the_source_changed_completes_nothing()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            SwitchToSecondSource();
            EndPivot();

            Assert.AreEqual(0, _second.CompletedPivots, "The old source's pivot shouldn't complete on the new source.");
            Assert.AreEqual(0, _first.CompletedPivots, "The old source has stopped waiting for its pivot.");
        }

        [Test]
        public void Started_landing_ending_after_the_source_changed_completes_nothing()
        {
            _first.RequestLanding(LandingId);
            StartLanding();
            SwitchToSecondSource();
            EndLanding();

            Assert.AreEqual(0, _second.CompletedLandings, "The old source's landing shouldn't complete on the new source.");
            Assert.AreEqual(0, _first.CompletedLandings, "The old source has stopped waiting for its landing.");
        }

        // As when the destination controller abandons a pivot because its trip was paused.
        [Test]
        public void Started_pivot_cancelled_by_its_source_is_dropped()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            _first.CancelPivot();

            Assert.IsFalse(_animator.applyRootMotion, "Root motion should be off once the pivot is cancelled.");

            EndPivot();

            Assert.AreEqual(0, _first.CompletedPivots, "A cancelled pivot shouldn't complete.");
        }

        // Something else (an emote or attack playing root motion) turned root motion on. The sync script only turns
        // off the root motion it turned on for a pivot, so a source change with no pivot leaves it alone.
        [Test]
        public void Root_motion_turned_on_elsewhere_stays_on_when_the_source_changes()
        {
            _animator.applyRootMotion = true;

            SwitchToSecondSource();

            Assert.IsTrue(_animator.applyRootMotion, "Root motion turned on elsewhere should stay on.");
        }

        // As when locomotion is held for an action: the hold cancels any pivot, whether or not one was requested.
        [Test]
        public void Root_motion_turned_on_elsewhere_stays_on_when_no_pivot_is_cancelled()
        {
            _animator.applyRootMotion = true;

            _first.CancelPivot();

            Assert.IsTrue(_animator.applyRootMotion, "Root motion turned on elsewhere should stay on.");
        }

        // Pivoting says a pivot is still wanted, so the controller can leave a pivot state as soon as it isn't
        // (cancelled off a ledge, or the source changed), rather than play the clip to its end.
        [Test]
        public void Pivoting_is_set_while_a_pivot_is_wanted()
        {
            _first.RequestPivot(PivotId);
            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should be set once requested.");

            StartPivot();
            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should stay set while it plays.");
        }

        [Test]
        public void Pivoting_is_cleared_when_the_pivot_ends()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should be set while the pivot plays");

            EndPivot();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Pivoting.Id));
        }

        [Test]
        public void Pivoting_is_cleared_when_the_pivot_is_cancelled()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should be set while the pivot plays");

            _first.CancelPivot();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Pivoting.Id));
        }

        [Test]
        public void Pivoting_is_cleared_when_the_source_changes()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should be set while the pivot plays");

            SwitchToSecondSource();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Pivoting.Id));
        }

        [UnityTest]
        public IEnumerator Pivoting_is_cleared_when_the_pivot_never_starts()
        {
            _first.RequestPivot(PivotId);
            Assume(_animator.GetBool(AnimatorParameters.Pivoting.Id), "Pivoting should be set once requested");

            // Past MovementAnimationSyncScript's start timeout.
            yield return new WaitForSeconds(0.5f);

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Pivoting.Id));
            Assert.AreEqual(1, _logger.Warnings.Count, "A warning should say the pivot didn't start.");
        }

        // A pivot or jump plays in its version for the planted foot, picked when it's requested.
        [Test]
        public void Pivot_id_is_the_left_foot_version_while_the_left_foot_is_planted()
        {
            _sync.SetRightFootPlanted(false);

            _first.RequestPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));

            Assert.AreEqual(LeftFootPlantedPivotId, _animator.GetInteger(AnimatorParameters.PivotId.Id));
        }

        [Test]
        public void Pivot_id_is_the_main_version_while_the_right_foot_is_planted()
        {
            _sync.SetRightFootPlanted(true);

            _first.RequestPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));

            Assert.AreEqual(PivotId, _animator.GetInteger(AnimatorParameters.PivotId.Id));
        }

        // The test Animator isn't humanoid, so there are no foot bones and the planted foot isn't known.
        [UnityTest]
        public IEnumerator Pivot_id_is_the_main_version_on_a_rig_without_feet()
        {
            yield return null;

            _first.RequestPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));

            Assert.AreEqual(PivotId, _animator.GetInteger(AnimatorParameters.PivotId.Id));
        }

        [Test]
        public void Pivot_without_a_left_foot_version_plays_for_the_left_foot()
        {
            _sync.SetRightFootPlanted(false);

            _first.RequestPivot(PivotId);

            Assert.AreEqual(PivotId, _animator.GetInteger(AnimatorParameters.PivotId.Id));
        }

        [Test]
        public void Jump_id_is_the_left_foot_version_while_the_left_foot_is_planted()
        {
            _sync.SetRightFootPlanted(false);

            _first.RequestJumpTrigger(new FootVariantId(JumpId, LeftFootPlantedJumpId));

            Assert.AreEqual(LeftFootPlantedJumpId, _animator.GetInteger(AnimatorParameters.JumpId.Id));
        }

        [Test]
        public void Jump_id_is_the_main_version_while_the_right_foot_is_planted()
        {
            _sync.SetRightFootPlanted(true);

            _first.RequestJumpTrigger(new FootVariantId(JumpId, LeftFootPlantedJumpId));

            Assert.AreEqual(JumpId, _animator.GetInteger(AnimatorParameters.JumpId.Id));
        }

        // The warning names the version that was played, as that's the transition that's missing.
        [UnityTest]
        public IEnumerator Pivot_that_does_not_start_is_warned_about_by_the_version_played()
        {
            _sync.SetRightFootPlanted(false);
            _first.RequestPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));

            // Past MovementAnimationSyncScript's start timeout.
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1, _logger.Warnings.Count, "A warning should say the pivot didn't start.");
            StringAssert.Contains($"ID {LeftFootPlantedPivotId}", _logger.Warnings[0]);
        }

        // MovementAnimationSyncScript's defaults: the walk clip moves at 1.5 m/s, and plays no slower than 0.33 of normal.
        [UnityTest]
        public IEnumerator Move_animation_speed_is_normal_at_walk_speed_and_above()
        {
            _first.CurrentVelocity = new Vector3(0f, 0f, 3f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1f, _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id), 0.01f);
        }

        [UnityTest]
        public IEnumerator Move_animation_speed_slows_in_proportion_below_walk_speed()
        {
            _first.CurrentVelocity = new Vector3(0f, 0f, 1f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1f / 1.5f, _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id), 0.02f);
        }

        [UnityTest]
        public IEnumerator Move_animation_speed_does_not_go_below_its_minimum()
        {
            _first.CurrentVelocity = new Vector3(0f, 0f, 0.2f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(0.33f, _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id), 0.01f);
        }

        [UnityTest]
        public IEnumerator Move_animation_speed_follows_the_clips_settings()
        {
            _clipsSettings.WalkSpeed = 2f;
            _clipsSettings.MinimumWalkPlaybackSpeed = 0.2f;
            _first.CurrentVelocity = new Vector3(0f, 0f, 0.5f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(0.25f, _animator.GetFloat(AnimatorParameters.MoveAnimationSpeed.Id), 0.02f);
        }

        [UnityTest]
        public IEnumerator Locomotion_gait_follows_the_movement_through_the_clip_speeds()
        {
            _first.CurrentVelocity = new Vector3(0f, 0f, DefaultAnimationClipsSettings.RunSpeed);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(GaitMapping.Run, _animator.GetFloat(AnimatorParameters.LocomotionGait.Id), 0.02f);
        }

        [UnityTest]
        public IEnumerator Locomotion_gait_follows_the_clips_settings()
        {
            _clipsSettings.RunSpeed = 4f;
            _first.CurrentVelocity = new Vector3(0f, 0f, 4f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(GaitMapping.Run, _animator.GetFloat(AnimatorParameters.LocomotionGait.Id), 0.02f);
        }

        // Relative to the character: moving to its right at strafe walk speed is a gait of 1 to the right.
        [UnityTest]
        public IEnumerator Strafe_gait_keeps_the_direction_of_the_movement()
        {
            _first.IsStrafing = true;
            _first.CurrentVelocity = new Vector3(DefaultAnimationClipsSettings.StrafeWalkSpeed, 0f, 0f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(GaitMapping.Walk, _animator.GetFloat(AnimatorParameters.StrafeGaitX.Id), 0.02f);
            Assert.AreEqual(0f, _animator.GetFloat(AnimatorParameters.StrafeGaitY.Id), 0.02f);
        }

        [UnityTest]
        public IEnumerator Strafe_animation_speed_rises_above_the_strafe_run_clip_speed()
        {
            _first.IsStrafing = true;
            _first.CurrentVelocity = new Vector3(0f, 0f, DefaultAnimationClipsSettings.StrafeRunSpeed * 1.5f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1.5f, _animator.GetFloat(AnimatorParameters.StrafeAnimationSpeed.Id), 0.02f);
        }

        // The cycle timing overrides are looked up by the pivot playing: the version the Animator was given.
        [Test]
        public void Playing_pivot_id_is_the_version_played_once_it_starts()
        {
            _sync.SetRightFootPlanted(false);
            _first.RequestPivot(new FootVariantId(PivotId, LeftFootPlantedPivotId));
            Assert.IsNull(_sync.PlayingPivotId, "No pivot should be playing before it starts.");

            StartPivot();

            Assert.AreEqual(LeftFootPlantedPivotId, _sync.PlayingPivotId);
        }

        [Test]
        public void Playing_pivot_id_is_kept_through_a_second_state_of_the_pivot()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            StartPivot();

            Assert.AreEqual(PivotId, _sync.PlayingPivotId);
        }

        [Test]
        public void Playing_pivot_id_is_cleared_when_the_pivot_ends()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_sync.PlayingPivotId == PivotId, "the pivot should be playing");

            EndPivot();

            Assert.IsNull(_sync.PlayingPivotId);
        }

        [Test]
        public void Playing_pivot_id_is_cleared_when_the_pivot_is_cancelled()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_sync.PlayingPivotId == PivotId, "the pivot should be playing");

            _first.CancelPivot();

            Assert.IsNull(_sync.PlayingPivotId);
        }

        [Test]
        public void Playing_pivot_id_is_cleared_when_the_source_changes()
        {
            _first.RequestPivot(PivotId);
            StartPivot();
            Assume(_sync.PlayingPivotId == PivotId, "the pivot should be playing");

            SwitchToSecondSource();

            Assert.IsNull(_sync.PlayingPivotId);
        }

        // Both blend trees follow the movement whichever state is playing, so switching strafe on or off starts the
        // other state mid-stride. Each used to sit at 0 (idle) until the switch, then blend up from there, so for a
        // moment the character played idle (arms at its sides) in the middle of a run.
        [UnityTest]
        public IEnumerator Strafing_is_set_while_the_source_strafes()
        {
            _first.IsStrafing = true;
            yield return null;

            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Strafing.Id));
        }

        [UnityTest]
        public IEnumerator Move_speed_follows_the_movement_while_strafing()
        {
            _first.IsStrafing = true;
            _first.CurrentVelocity = new Vector3(0f, 0f, 3f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(3f, _animator.GetFloat(AnimatorParameters.MoveSpeed.Id), 0.05f);
        }

        [UnityTest]
        public IEnumerator Strafe_direction_follows_the_movement_while_not_strafing()
        {
            _first.CurrentVelocity = new Vector3(2f, 0f, 1f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(2f, _animator.GetFloat(AnimatorParameters.StrafeX.Id), 0.05f);
            Assert.AreEqual(1f, _animator.GetFloat(AnimatorParameters.StrafeY.Id), 0.05f);
        }

        [Test]
        public void Jumping_is_cleared_when_the_source_changes()
        {
            _first.BeginJump();
            Assume(_animator.GetBool(AnimatorParameters.Jumping.Id), "Jumping should be set while jumping");

            SwitchToSecondSource();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Jumping.Id), "The old source's jump shouldn't carry over.");
        }

        [Test]
        public void Falling_is_cleared_when_the_source_changes()
        {
            _first.BeginFall();
            Assume(_animator.GetBool(AnimatorParameters.Falling.Id), "Falling should be set while falling");

            SwitchToSecondSource();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Falling.Id), "The old source's fall shouldn't carry over.");
        }

        [Test]
        public void Jump_trigger_is_reset_when_the_source_changes()
        {
            _first.RequestJumpTrigger(1);
            Assume(_animator.GetBool(AnimatorParameters.Jump.Id), "the Jump trigger should be set for a deferred jump");

            SwitchToSecondSource();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Jump.Id), "The old source's jump trigger should be reset.");
        }

        [Test]
        public void Jump_id_is_set_with_the_jump_trigger()
        {
            _first.RequestJumpTrigger(5);

            Assert.AreEqual(5, _animator.GetInteger(AnimatorParameters.JumpId.Id));
            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Jump.Id), "The Jump trigger should be set.");
        }

        [Test]
        public void Jump_trigger_is_reset_when_cancelled()
        {
            _first.RequestJumpTrigger(1);
            Assume(_animator.GetBool(AnimatorParameters.Jump.Id), "the Jump trigger should be set for a deferred jump");

            _first.CancelJumpTrigger();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Jump.Id), "A cancelled jump trigger should be reset.");
        }

        // Landing says a landing is still wanted, so the controller can leave a landing state as soon as it isn't
        // (cancelled, or the source changed), rather than play the clip to its end.
        [Test]
        public void Landing_is_set_while_a_landing_is_wanted()
        {
            _first.RequestLanding(LandingId);
            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should be set once requested.");

            StartLanding();
            Assert.IsTrue(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should stay set while it plays.");
        }

        [Test]
        public void Landing_is_cleared_when_the_landing_ends()
        {
            _first.RequestLanding(LandingId);
            StartLanding();
            Assume(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should be set while the landing plays");

            EndLanding();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Landing.Id));
        }

        [Test]
        public void Landing_is_cleared_when_the_landing_is_cancelled()
        {
            _first.RequestLanding(LandingId);
            StartLanding();
            Assume(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should be set while the landing plays");

            _first.CancelLanding();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Landing.Id));
        }

        [Test]
        public void Landing_is_cleared_when_cancelled_before_it_starts()
        {
            _first.RequestLanding(LandingId);
            Assume(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should be set for the landing");

            _first.CancelLanding();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Landing.Id));
        }

        [Test]
        public void Landing_is_cleared_when_the_source_changes()
        {
            _first.RequestLanding(LandingId);
            StartLanding();
            Assume(_animator.GetBool(AnimatorParameters.Landing.Id), "Landing should be set while the landing plays");

            SwitchToSecondSource();

            Assert.IsFalse(_animator.GetBool(AnimatorParameters.Landing.Id), "The old source's landing should be dropped.");
        }

        static void Assume(bool condition, string failure) =>
            Assert.IsTrue(condition, $"Setup failed: {failure}.");

        void SwitchToSecondSource()
        {
            var changesBefore = _activeSourceChangedCount;

            _second.IsActive = true;
            _first.IsActive = false;

            Assert.AreEqual(
                changesBefore + 1,
                _activeSourceChangedCount,
                "Setup failed: the second source should have taken over.");
        }

        void StartPivot() => _pivot.OnStateEnter(_animator, default, 0);

        void EndPivot() => _pivot.OnStateMachineExit(_animator, 0);

        void StartLanding() => _landing.OnStateEnter(_animator, default, 0);

        void EndLanding() => _landing.OnStateMachineExit(_animator, 0);
    }
}
