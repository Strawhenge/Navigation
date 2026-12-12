using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // A controller the checker finds nothing wrong with: TestControllers.ReferenceShaped, plus the parameters, gait
    // trees, clips (the wind-up's with an OnJumpLaunch event), the transitions that stop pivots and landings, and
    // exits to Strafing. Tests break one thing at a time.
    static class CheckableControllers
    {
        public static CheckableController Create()
        {
            var parts = TestControllers.ReferenceShaped();
            var controller = parts.Controller;
            var root = parts.Root;
            var created = new List<Object> { controller };

            AnimationClip Clip(string name)
            {
                var clip = new AnimationClip { name = name };
                created.Add(clip);
                return clip;
            }

            AnimatorParameterContract.Ensure(controller);

            var idle = Clip("Idle");
            var walk = Clip("Walk");
            parts.Locomotion.motion = LocomotionTree(idle, walk, Clip("Run"), Clip("Sprint"), created);
            SetStateParameters(parts.Locomotion, AnimatorParameters.MoveAnimationSpeed.Name,
                AnimatorParameters.LocomotionCycleOffset.Name);

            parts.Strafing.motion = StrafingTree(idle, Clip("Strafe Walk"), Clip("Strafe Run"), created);
            SetStateParameters(parts.Strafing, AnimatorParameters.StrafeAnimationSpeed.Name,
                AnimatorParameters.StrafeCycleOffset.Name);

            AddTransition(parts.Locomotion, parts.Strafing, AnimatorConditionMode.If, AnimatorParameters.Strafing.Name);
            AddTransition(parts.Strafing, parts.Locomotion, AnimatorConditionMode.IfNot,
                AnimatorParameters.Strafing.Name);

            parts.PivotState.motion = Clip("Running Turn");
            AddExits(parts.PivotState, AnimatorParameters.Pivoting.Name);

            parts.LandingState.motion = Clip("Hard Landing");
            AddExits(parts.LandingState, AnimatorParameters.Landing.Name);
            foreach (var transition in root.anyStateTransitions)
                transition.canTransitionToSelf = false;

            var windUpClip = Clip("Begin Jump");
            AnimationUtility.SetAnimationEvents(windUpClip, new[]
            {
                new AnimationEvent { functionName = nameof(MovementAnimationRelayScript.OnJumpLaunch) }
            });
            parts.WindUp.motion = windUpClip;

            var toWindUp = parts.Locomotion.AddTransition(parts.WindUp);
            toWindUp.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jump.Name);
            toWindUp.AddCondition(AnimatorConditionMode.Equals, TestControllers.JumpId, AnimatorParameters.JumpId.Name);

            parts.Airborne.motion = Clip("Airborne");
            var landed = parts.Airborne.AddExitTransition();
            landed.hasExitTime = false;
            landed.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Jumping.Name);

            AddSubStateMachineExits(root, parts.Pivot, parts);
            AddSubStateMachineExits(root, parts.Landing, parts);
            AddSubStateMachineExits(root, parts.Jumping, parts);

            foreach (var walked in AnimatorControllerWalker.WalkTransitions(controller))
            {
                if (walked.Transition is AnimatorStateTransition stateTransition)
                    stateTransition.hasFixedDuration = true;
            }

            return new CheckableController(parts, created);
        }

        static BlendTree LocomotionTree(
            AnimationClip idle,
            AnimationClip walk,
            AnimationClip run,
            AnimationClip sprint,
            List<Object> created)
        {
            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = AnimatorParameters.LocomotionGait.Name,
                useAutomaticThresholds = false
            };

            tree.AddChild(idle, GaitMapping.Idle);
            tree.AddChild(walk, GaitMapping.SlowestWalk);
            tree.AddChild(walk, GaitMapping.Walk);
            tree.AddChild(run, GaitMapping.Run);
            tree.AddChild(sprint, GaitMapping.Sprint);

            created.Add(tree);
            return tree;
        }

        static BlendTree StrafingTree(AnimationClip idle, AnimationClip walk, AnimationClip run, List<Object> created)
        {
            var tree = new BlendTree
            {
                name = "Strafing",
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = AnimatorParameters.StrafeGaitX.Name,
                blendParameterY = AnimatorParameters.StrafeGaitY.Name
            };

            tree.AddChild(idle, Vector2.zero);

            foreach (var direction in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                tree.AddChild(walk, direction * GaitMapping.Walk);
                tree.AddChild(run, direction * GaitMapping.Run);
            }

            created.Add(tree);
            return tree;
        }

        static void SetStateParameters(AnimatorState state, string speed, string cycleOffset)
        {
            state.speedParameterActive = true;
            state.speedParameter = speed;
            state.cycleOffsetParameterActive = true;
            state.cycleOffsetParameter = cycleOffset;
        }

        static void AddTransition(
            AnimatorState from,
            AnimatorState to,
            AnimatorConditionMode mode,
            string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.AddCondition(mode, 0, parameter);
        }

        // To Exit when the clip ends, and straight away when the flag is cleared.
        static void AddExits(AnimatorState state, string flag)
        {
            state.AddExitTransition().hasExitTime = true;

            var stop = state.AddExitTransition();
            stop.hasExitTime = false;
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, flag);
        }

        static void AddSubStateMachineExits(
            AnimatorStateMachine root,
            AnimatorStateMachine subStateMachine,
            ReferenceShapedController parts)
        {
            root.AddStateMachineTransition(subStateMachine, parts.Strafing)
                .AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Strafing.Name);
            root.AddStateMachineTransition(subStateMachine, parts.Locomotion);
        }
    }
}
