using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The checker finds nothing wrong with a controller set up as the package needs, and reports each way one can be
    // set up wrong. Each test breaks one thing in a controller it would otherwise pass.
    public class AnimatorControllerCheckerTests
    {
        CheckableController _checkable;
        ReferenceShapedController _parts;
        List<IdAsset> _pivots;
        List<IdAsset> _jumps;
        List<IdAsset> _landings;
        List<ProfileIdSet> _profiles;
        readonly List<Object> _created = new();

        [SetUp]
        public void SetUp()
        {
            _checkable = CheckableControllers.Create();
            _parts = _checkable.Parts;

            _pivots = new List<IdAsset> { Track(TestIdAssets.Pivot(TestControllers.PivotId, "Running Turn")) };
            _jumps = new List<IdAsset> { Track(TestIdAssets.Jump(TestControllers.JumpId, "Begin Jump")) };
            _landings = new List<IdAsset> { Track(TestIdAssets.Landing(TestControllers.LandingId, "Hard Landing")) };

            _profiles = new List<ProfileIdSet>
            {
                ProfileSet(
                    pivots: new[] { new ProfileId("Test settings, Moving Pivots", TestControllers.PivotId) },
                    jumps: new[] { new ProfileId("Test settings, Jumps", TestControllers.JumpId) },
                    strafeJumps: new[] { new ProfileId("Test settings, Strafe Jumps", TestControllers.JumpId) },
                    landings: new[] { new ProfileId("Test settings, Jump Landings", TestControllers.LandingId) })
            };
        }

        [TearDown]
        public void TearDown()
        {
            _checkable.Destroy();

            foreach (var created in _created)
            {
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void Finds_nothing_wrong_with_a_controller_set_up_as_the_package_needs()
        {
            var findings = Check();

            CollectionAssert.IsEmpty(findings, Describe(findings));
        }

        [Test]
        public void Reports_a_missing_pivot_sub_state_machine_as_an_error()
        {
            _parts.Root.RemoveStateMachine(_parts.Pivot);

            AssertFinds(CheckFindingKind.LayoutProblem, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_missing_parameter()
        {
            _parts.Controller.RemoveParameter(IndexOfParameter(AnimatorParameters.LocomotionGait.Name));

            AssertFinds(CheckFindingKind.MissingParameter, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_parameter_with_the_wrong_type()
        {
            _parts.Controller.RemoveParameter(IndexOfParameter(AnimatorParameters.Pivoting.Name));
            _parts.Controller.AddParameter(AnimatorParameters.Pivoting.Name, AnimatorControllerParameterType.Trigger);

            AssertFinds(CheckFindingKind.WrongParameterType, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_leftover_right_foot_planted_parameter_and_conditions()
        {
            _parts.Controller.AddParameter("Right Foot Planted", AnimatorControllerParameterType.Bool);
            _parts.Locomotion.transitions[0].AddCondition(AnimatorConditionMode.If, 0, "Right Foot Planted");

            var findings = Check().Where(x => x.Kind == CheckFindingKind.LeftoverParameter).ToArray();

            Assert.AreEqual(2, findings.Length, Describe(findings));
        }

        [Test]
        public void Reports_a_condition_on_a_parameter_that_does_not_exist()
        {
            _parts.Locomotion.transitions[0].AddCondition(AnimatorConditionMode.If, 0, "Not A Parameter");

            AssertFinds(CheckFindingKind.UnknownConditionParameter, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_transition_that_goes_nowhere()
        {
            var orphan = _parts.Locomotion.AddTransition(_parts.PivotState);
            orphan.destinationState = null;

            AssertFinds(CheckFindingKind.OrphanedTransition, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_normalized_duration_as_a_hint()
        {
            var transition = _parts.Locomotion.transitions[0];
            transition.hasFixedDuration = false;
            transition.duration = 0.1f;

            AssertFinds(CheckFindingKind.NormalizedDuration, CheckSeverity.Info);
        }

        [Test]
        public void Reports_mixed_write_defaults()
        {
            _parts.PivotState.writeDefaultValues = false;

            AssertFinds(CheckFindingKind.MixedWriteDefaults, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_pivot_state_that_cannot_be_stopped()
        {
            RemoveStopTransition(_parts.PivotState, AnimatorParameters.Pivoting.Name);

            AssertFinds(CheckFindingKind.MissingStopTransition, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_landing_state_that_cannot_be_stopped()
        {
            RemoveStopTransition(_parts.LandingState, AnimatorParameters.Landing.Name);

            AssertFinds(CheckFindingKind.MissingStopTransition, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_pivot_entered_from_any_state()
        {
            var transition = _parts.Root.AddAnyStateTransition(_parts.PivotState);
            transition.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Pivoting.Name);

            AssertFinds(CheckFindingKind.PivotFromAnyState, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_landing_from_any_state_that_can_transition_to_itself()
        {
            _parts.Root.anyStateTransitions[0].canTransitionToSelf = true;

            AssertFinds(CheckFindingKind.LandingCanTransitionToSelf, CheckSeverity.Error);
        }

        [Test]
        public void Reports_two_states_entered_from_one_place_on_the_same_id()
        {
            var other = _parts.Pivot.AddState("Other Turn");
            other.motion = _parts.PivotState.motion;
            other.AddExitTransition().hasExitTime = true;
            var stop = other.AddExitTransition();
            stop.hasExitTime = false;
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Pivoting.Name);

            var toOther = _parts.Locomotion.AddTransition(other);
            toOther.hasFixedDuration = true;
            toOther.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Pivoting.Name);
            toOther.AddCondition(AnimatorConditionMode.Equals, TestControllers.PivotId, AnimatorParameters.PivotId.Name);

            AssertFinds(CheckFindingKind.SameIdTwice, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_locomotion_without_a_blend_tree()
        {
            _parts.Locomotion.motion = _parts.PivotState.motion;

            AssertFinds(CheckFindingKind.GaitTreeMissing, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_locomotion_tree_on_another_parameter()
        {
            _checkable.LocomotionTree.blendParameter = AnimatorParameters.MoveSpeed.Name;

            AssertFinds(CheckFindingKind.GaitTreeParameter, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_strafing_tree_of_another_type()
        {
            _checkable.StrafingTree.blendType = BlendTreeType.FreeformCartesian2D;

            AssertFinds(CheckFindingKind.GaitTreeType, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_locomotion_threshold_that_is_not_a_gait()
        {
            SetChildren(_checkable.LocomotionTree, (index, child) =>
            {
                if (index == 2)
                    child.threshold = 1.5f;

                return child;
            });

            var findings = Check().Where(x => x.Kind == CheckFindingKind.GaitTreeThreshold).ToArray();

            Assert.AreEqual(2, findings.Length, "Expected the odd threshold and the missing walk. " +
                                                Describe(findings));
        }

        [Test]
        public void Reports_a_strafe_position_that_is_not_a_gait()
        {
            SetChildren(_checkable.StrafingTree, (index, child) =>
            {
                if (index == 1)
                    child.position = new Vector2(0f, 1.5f);

                return child;
            });

            AssertFinds(CheckFindingKind.GaitTreeThreshold, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_child_time_scale_other_than_1()
        {
            SetChildren(_checkable.LocomotionTree, (index, child) =>
            {
                if (index == 4)
                    child.timeScale = 1.5f;

                return child;
            });

            AssertFinds(CheckFindingKind.GaitTreeTimeScale, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_state_without_its_speed_parameter()
        {
            _parts.Strafing.speedParameterActive = false;

            AssertFinds(CheckFindingKind.StateParameter, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_state_with_no_motion()
        {
            _parts.LandingState.motion = null;

            AssertFinds(CheckFindingKind.MissingMotion, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_a_wind_up_clip_without_an_on_jump_launch_event()
        {
            AnimationUtility.SetAnimationEvents((AnimationClip)_parts.WindUp.motion, Array.Empty<AnimationEvent>());

            AssertFinds(CheckFindingKind.MissingJumpLaunchEvent, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_wind_up_clip_an_override_puts_in_place_without_an_on_jump_launch_event()
        {
            var replacement = new AnimationClip { name = "Other Begin Jump" };
            _created.Add(replacement);

            var overrides = new AnimatorOverrideController(_parts.Controller);
            _created.Add(overrides);
            overrides[(AnimationClip)_parts.WindUp.motion] = replacement;

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(overrides, out var resolved), "Setup failed.");

            var findings = AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));

            Assert.IsTrue(findings.Any(x => x.Kind == CheckFindingKind.MissingJumpLaunchEvent), Describe(findings));
        }

        [Test]
        public void Reports_a_landing_exit_that_ignores_strafing()
        {
            RemoveStateMachineTransitionsToStrafing(_parts.Landing);

            AssertFinds(CheckFindingKind.ExitIgnoresStrafing, CheckSeverity.Warning);
        }

        [Test]
        public void Accepts_a_way_back_to_strafing_from_a_state_inside_the_sub_state_machine()
        {
            RemoveStateMachineTransitionsToStrafing(_parts.Jumping);
            var landed = _parts.Airborne.AddTransition(_parts.Strafing);
            landed.hasFixedDuration = true;
            landed.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Jumping.Name);
            landed.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Strafing.Name);

            var findings = Check();

            Assert.IsFalse(findings.Any(x => x.Kind == CheckFindingKind.ExitIgnoresStrafing), Describe(findings));
        }

        [Test]
        public void Reports_an_id_no_asset_has()
        {
            _landings.Clear();

            AssertFinds(CheckFindingKind.IdWithoutAsset, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_assets_with_the_same_id()
        {
            _pivots.Add(Track(TestIdAssets.Pivot(TestControllers.PivotId, "Running Turn Copy")));

            AssertFinds(CheckFindingKind.DuplicateAssetId, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_an_id_too_large_for_a_condition()
        {
            _pivots.Add(Track(TestIdAssets.Pivot(20000000, "Huge")));

            AssertFinds(CheckFindingKind.IdTooLarge, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_left_foot_id_with_no_transition()
        {
            _profiles.Add(ProfileSet(pivots: new[] { new ProfileId("Other settings", TestControllers.PivotId, 99) }));

            AssertFinds(CheckFindingKind.ProfileIdWithoutTransition, CheckSeverity.Error);
        }

        [Test]
        public void Reports_a_strafe_jump_with_no_transition_from_strafing()
        {
            foreach (var transition in _parts.Strafing.transitions.Where(x => x.destinationState == _parts.WindUp))
                _parts.Strafing.RemoveTransition(transition);

            AssertFinds(CheckFindingKind.ProfileIdWithoutTransition, CheckSeverity.Error);
        }

        [Test]
        public void Reports_an_id_paired_with_different_left_foot_versions()
        {
            AddLeftFootPivotState(7);
            _profiles.Add(ProfileSet(pivots: new[] { new ProfileId("Other settings", TestControllers.PivotId, 7) }));

            AssertFinds(CheckFindingKind.InconsistentPairing, CheckSeverity.Warning);
        }

        [Test]
        public void Reports_an_id_paired_with_itself()
        {
            _profiles.Add(ProfileSet(pivots: new[]
            {
                new ProfileId("Other settings", TestControllers.PivotId, TestControllers.PivotId)
            }));

            AssertFinds(CheckFindingKind.PairedWithItself, CheckSeverity.Warning);
        }

        [Test]
        public void Hints_at_foot_variant_states_no_profile_pairs()
        {
            _parts.PivotState.name = "Running Turn Right Planted";
            AddLeftFootPivotState(7).name = "Running Turn Left Planted";

            AssertFinds(CheckFindingKind.UnpairedFootVariants, CheckSeverity.Info);
        }

        IReadOnlyList<CheckFinding> Check()
        {
            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_parts.Controller, out var resolved), "Setup failed.");

            return AnimatorControllerChecker.Check(new AnimatorCheckArgs(
                resolved,
                new ProjectIds(_pivots, _jumps, _landings),
                _profiles));
        }

        void AssertFinds(CheckFindingKind kind, CheckSeverity severity)
        {
            var findings = Check();

            Assert.IsTrue(findings.Any(x => x.Kind == kind && x.Severity == severity),
                $"Expected {severity} {kind}. {Describe(findings)}");
        }

        IdAsset Track(IdAsset asset)
        {
            _created.Add(asset.Asset);
            return asset;
        }

        int IndexOfParameter(string name) => Array.FindIndex(_parts.Controller.parameters, x => x.name == name);

        // A pivot state for another ID, set up as the checker needs, with a pivot asset for it.
        AnimatorState AddLeftFootPivotState(int id)
        {
            var state = _parts.Pivot.AddState("Left Foot Turn");
            state.motion = _parts.PivotState.motion;
            state.mirror = true;
            state.AddExitTransition().hasExitTime = true;
            var stop = state.AddExitTransition();
            stop.hasExitTime = false;
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Pivoting.Name);

            var enter = _parts.Locomotion.AddTransition(state);
            enter.hasFixedDuration = true;
            enter.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Pivoting.Name);
            enter.AddCondition(AnimatorConditionMode.Equals, id, AnimatorParameters.PivotId.Name);

            _pivots.Add(Track(TestIdAssets.Pivot(id, "Left Foot Turn")));
            return state;
        }

        void RemoveStateMachineTransitionsToStrafing(AnimatorStateMachine stateMachine)
        {
            foreach (var transition in _parts.Root.GetStateMachineTransitions(stateMachine))
            {
                if (transition.destinationState == _parts.Strafing)
                    _parts.Root.RemoveStateMachineTransition(stateMachine, transition);
            }
        }

        static void RemoveStopTransition(AnimatorState state, string flag)
        {
            foreach (var transition in state.transitions)
            {
                if (transition.conditions.Any(x => x.parameter == flag))
                    state.RemoveTransition(transition);
            }
        }

        static void SetChildren(BlendTree tree, Func<int, ChildMotion, ChildMotion> change)
        {
            var children = tree.children;

            for (var i = 0; i < children.Length; i++)
                children[i] = change(i, children[i]);

            tree.children = children;
        }

        static ProfileIdSet ProfileSet(
            ProfileId[] pivots = null,
            ProfileId[] jumps = null,
            ProfileId[] strafeJumps = null,
            ProfileId[] landings = null) =>
            new(
                pivots ?? Array.Empty<ProfileId>(),
                jumps ?? Array.Empty<ProfileId>(),
                strafeJumps ?? Array.Empty<ProfileId>(),
                landings ?? Array.Empty<ProfileId>());

        static string Describe(IEnumerable<CheckFinding> findings) =>
            "Findings: " + string.Join(" | ", findings.Select(x => x.ToString()));
    }
}
