using Strawhenge.Common.Unity;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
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

        static void CheckStrafing(AnimatorCheckContext context, AnimatorState state)
        {
            if (state.motion is BlendTree tree)
            {
                if (tree.blendType != BlendTreeType.FreeformDirectional2D)
                {
                    context.Error(
                        CheckFindingKind.GaitTreeType,
                        $"'{state.name}' (Strafing) plays a {tree.blendType} blend tree. It needs to be 2D " +
                        "Freeform Directional.",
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
                            $"'{NameOf(child)}' is {radius:0.##} from the centre of '{state.name}' (Strafing). " +
                            "Its positions are gaits: idle at the centre, walks at 1, runs at 2.",
                            state);
                    }
                }

                foreach (var (radius, name) in StrafeRadii)
                {
                    if (!children.Any(x => Mathf.Abs(x.position.magnitude - radius) <= Tolerance))
                    {
                        context.Warning(
                            CheckFindingKind.GaitTreeThreshold,
                            $"'{state.name}' (Strafing) has nothing at {radius} ({name}).",
                            state);
                    }
                }

                CheckTimeScales(context, state, children);
            }
            else
            {
                context.Error(
                    CheckFindingKind.GaitTreeMissing,
                    $"'{state.name}' (Strafing) needs a 2D Freeform Directional blend tree on " +
                    $"'{AnimatorParameters.StrafeGaitX.Name}' and '{AnimatorParameters.StrafeGaitY.Name}'.",
                    state);
            }

            CheckStateParameters(
                context, state, AnimatorParameters.StrafeAnimationSpeed, AnimatorParameters.StrafeCycleOffset);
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
