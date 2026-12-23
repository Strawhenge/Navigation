using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The Locomotion and Strafing blend trees blend on gaits with fixed thresholds (GaitMapping), the same for every
    // character whatever its clips, and play at the speed parameters the sync script sets.
    static class GaitTreeCheck
    {
        const float Tolerance = 0.01f;

        static readonly (float gait, string name)[] LocomotionThresholds =
        {
            (GaitMapping.Idle, "idle"),
            (GaitMapping.SlowestWalk, "slowest walk"),
            (GaitMapping.Walk, "walk"),
            (GaitMapping.Run, "run"),
            (GaitMapping.Sprint, "sprint")
        };

        static readonly (float value, string name)[] StrafeLegsThresholds =
        {
            (NavigationLayerGenerator.ForwardLegsThreshold, "forward legs"),
            (NavigationLayerGenerator.BackwardLegsThreshold, "backward legs")
        };

        static readonly (float radius, string name)[] StrafeRadii =
        {
            (GaitMapping.Idle, "idle, at the centre"),
            (GaitMapping.Walk, "the walk ring"),
            (GaitMapping.Run, "the run ring")
        };

        public static void Run(AnimatorCheckContext context)
        {
            if (context.Layout.Locomotion.HasSome(out var locomotion))
                CheckLocomotion(context, locomotion);

            if (context.Layout.Strafing.HasSome(out var strafing))
                CheckStrafing(context, strafing);
        }

        static void CheckLocomotion(AnimatorCheckContext context, AnimatorState state)
        {
            if (state.motion is BlendTree tree)
            {
                if (tree.blendType != BlendTreeType.Simple1D)
                {
                    context.Error(
                        CheckFindingKind.GaitTreeType,
                        $"'{state.name}' (Locomotion) plays a {tree.blendType} blend tree. It needs to be 1D.",
                        state);
                }

                CheckParameter(context, state, tree.blendParameter, AnimatorParameters.LocomotionGait);

                if (tree.useAutomaticThresholds)
                {
                    context.Warning(
                        CheckFindingKind.GaitTreeThreshold,
                        $"'{state.name}' (Locomotion) has Automate Thresholds on. Turn it off and set the gait " +
                        "thresholds: idle 0, walk 0.5 and 1, run 2, sprint 3.",
                        state);
                }

                var children = tree.children;

                foreach (var child in children)
                {
                    if (!LocomotionThresholds.Any(x => Mathf.Abs(x.gait - child.threshold) <= Tolerance))
                    {
                        context.Warning(
                            CheckFindingKind.GaitTreeThreshold,
                            $"'{NameOf(child)}' is at {child.threshold} in '{state.name}' (Locomotion). Its " +
                            "thresholds are gaits: idle 0, walk 0.5 and 1, run 2, sprint 3.",
                            state);
                    }
                }

                foreach (var (gait, name) in LocomotionThresholds)
                {
                    if (!children.Any(x => Mathf.Abs(x.threshold - gait) <= Tolerance))
                    {
                        context.Warning(
                            CheckFindingKind.GaitTreeThreshold,
                            $"'{state.name}' (Locomotion) has nothing at {gait} ({name}).",
                            state);
                    }
                }

                CheckTimeScales(context, state, children);
            }
            else
            {
                context.Error(
                    CheckFindingKind.GaitTreeMissing,
                    $"'{state.name}' (Locomotion) needs a 1D blend tree on '{AnimatorParameters.LocomotionGait.Name}'.",
                    state);
            }

            CheckStateParameters(
                context, state, AnimatorParameters.MoveAnimationSpeed, AnimatorParameters.LocomotionCycleOffset);
        }

        // One 2D Freeform Directional tree, or, for clips that turn the legs round going backwards, a 1D tree on
        // 'Strafe Legs' holding the forward-legs tree at 0 and the backward-legs tree at 1, each 2D.
        static void CheckStrafing(AnimatorCheckContext context, AnimatorState state)
        {
            switch (state.motion)
            {
                case BlendTree tree when IsSplitByLegs(tree):
                    CheckStrafeLegs(context, state, tree);
                    break;
                case BlendTree tree:
                    CheckStrafingTree(context, state, tree);
                    break;
                default:
                    context.Error(
                        CheckFindingKind.GaitTreeMissing,
                        $"'{state.name}' (Strafing) needs a 2D Freeform Directional blend tree on " +
                        $"'{AnimatorParameters.StrafeGaitX.Name}' and '{AnimatorParameters.StrafeGaitY.Name}', or a " +
                        $"1D tree on '{AnimatorParameters.StrafeLegs.Name}' holding two.",
                        state);
                    break;
            }

            CheckStateParameters(
                context, state, AnimatorParameters.StrafeAnimationSpeed, AnimatorParameters.StrafeCycleOffset);
        }

        static bool IsSplitByLegs(BlendTree tree) =>
            tree.blendType == BlendTreeType.Simple1D && tree.blendParameter == AnimatorParameters.StrafeLegs.Name;

        static void CheckStrafeLegs(AnimatorCheckContext context, AnimatorState state, BlendTree tree)
        {
            if (tree.useAutomaticThresholds)
            {
                context.Warning(
                    CheckFindingKind.GaitTreeThreshold,
                    $"'{state.name}' (Strafing) has Automate Thresholds on. Turn it off: forward legs at 0, " +
                    "backward legs at 1.",
                    state);
            }

            var children = tree.children;

            foreach (var (threshold, name) in StrafeLegsThresholds)
            {
                var found = children.Where(x => Mathf.Abs(x.threshold - threshold) <= Tolerance).ToArray();

                if (found.Length == 0 || found[0].motion is not BlendTree legsTree)
                {
                    context.Error(
                        CheckFindingKind.GaitTreeMissing,
                        $"'{state.name}' (Strafing) needs a 2D Freeform Directional tree at {threshold} ({name}).",
                        state);
                    continue;
                }

                CheckStrafingTree(context, state, legsTree);
            }

            foreach (var child in children.Where(x =>
                         !StrafeLegsThresholds.Any(threshold => Mathf.Abs(threshold.value - x.threshold) <= Tolerance)))
            {
                context.Warning(
                    CheckFindingKind.GaitTreeThreshold,
                    $"'{NameOf(child)}' is at {child.threshold} in '{state.name}' (Strafing). Its thresholds are " +
                    "the legs: forward legs at 0, backward legs at 1.",
                    state);
            }
        }

        static void CheckStrafingTree(AnimatorCheckContext context, AnimatorState state, BlendTree tree)
        {
            var where = tree.name == state.name ? $"'{state.name}' (Strafing)" : $"'{tree.name}' in '{state.name}'";

            if (tree.blendType != BlendTreeType.FreeformDirectional2D)
            {
                context.Error(
                    CheckFindingKind.GaitTreeType,
                    $"{where} is a {tree.blendType} blend tree. It needs to be 2D Freeform Directional.",
                    state);
            }

            CheckParameter(context, state, tree.blendParameter, AnimatorParameters.StrafeGaitX);
            CheckParameter(context, state, tree.blendParameterY, AnimatorParameters.StrafeGaitY);

            var children = tree.children;

            foreach (var child in children)
            {
                var radius = child.position.magnitude;

                if (!StrafeRadii.Any(x => Mathf.Abs(x.radius - radius) <= Tolerance))
                {
                    context.Warning(
                        CheckFindingKind.GaitTreeThreshold,
                        $"'{NameOf(child)}' is {radius:0.##} from the centre of {where}. Its positions are " +
                        "gaits: idle at the centre, walks at 1, runs at 2.",
                        state);
                }
            }

            foreach (var (radius, name) in StrafeRadii)
            {
                if (!children.Any(x => Mathf.Abs(x.position.magnitude - radius) <= Tolerance))
                {
                    context.Warning(
                        CheckFindingKind.GaitTreeThreshold,
                        $"{where} has nothing at {radius} ({name}).",
                        state);
                }
            }

            CheckTimeScales(context, state, children);
        }

        static void CheckParameter(
            AnimatorCheckContext context,
            AnimatorState state,
            string parameter,
            AnimatorParameter expected)
        {
            if (parameter == expected.Name)
                return;

            context.Error(
                CheckFindingKind.GaitTreeParameter,
                $"'{state.name}' blends on '{parameter}'. It needs to blend on '{expected.Name}'.",
                state);
        }

        // The gaits make each clip cover the ground at the character's speed only at its normal rate.
        static void CheckTimeScales(AnimatorCheckContext context, AnimatorState state, ChildMotion[] children)
        {
            foreach (var child in children.Where(x => !Mathf.Approximately(x.timeScale, 1f)))
            {
                context.Warning(
                    CheckFindingKind.GaitTreeTimeScale,
                    $"'{NameOf(child)}' plays at time scale {child.timeScale} in '{state.name}'. Leave it at 1: " +
                    "the gaits and the animation speed parameters set how fast it plays.",
                    state);
            }
        }

        static void CheckStateParameters(
            AnimatorCheckContext context,
            AnimatorState state,
            AnimatorParameter speed,
            AnimatorParameter cycleOffset)
        {
            if (!state.speedParameterActive || state.speedParameter != speed.Name)
            {
                context.Warning(
                    CheckFindingKind.StateParameter,
                    $"'{state.name}' needs its speed multiplied by '{speed.Name}', so slow walks and fast runs " +
                    "don't slide.",
                    state);
            }

            if (!state.cycleOffsetParameterActive || state.cycleOffsetParameter != cycleOffset.Name)
            {
                context.Warning(
                    CheckFindingKind.StateParameter,
                    $"'{state.name}' needs its cycle offset from '{cycleOffset.Name}', so it carries on in step " +
                    "after a pivot or a strafe switch.",
                    state);
            }
        }

        static string NameOf(ChildMotion child) => child.motion != null ? child.motion.name : "(empty)";
    }
}
