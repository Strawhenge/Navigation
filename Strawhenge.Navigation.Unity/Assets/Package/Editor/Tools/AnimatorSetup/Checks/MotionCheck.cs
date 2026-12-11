using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // States with nothing to play, and jump wind-ups whose clips never launch the jump.
    static class MotionCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            if (!context.LayerRoot.HasSome(out var layerRoot))
                return;

            foreach (var state in AnimatorControllerWalker.States(layerRoot))
                CheckMotion(context, state);

            foreach (var windUp in WindUps(context))
                CheckJumpLaunchEvent(context, windUp);
        }

        static void CheckMotion(AnimatorCheckContext context, AnimatorState state)
        {
            if (state.motion == null)
            {
                context.Warning(CheckFindingKind.MissingMotion, $"'{state.name}' has no motion.", state);
                return;
            }

            if (state.motion is BlendTree tree && HasEmptyChild(tree))
            {
                context.Warning(
                    CheckFindingKind.MissingMotion,
                    $"'{state.name}' has a blend tree with an empty child.",
                    state);
            }
        }

        static bool HasEmptyChild(BlendTree tree) =>
            tree.children.Any(x => x.motion == null || x.motion is BlendTree child && HasEmptyChild(child));

        // The states entered on the 'Jump' trigger.
        static IEnumerable<AnimatorState> WindUps(AnimatorCheckContext context) =>
            context.Transitions
                .Where(x => x.LayerIndex == context.Layout.LayerIndex &&
                            x.Transition.destinationState != null &&
                            AnimatorConditions.Has(x.Transition, AnimatorParameters.Jump, AnimatorConditionMode.If))
                .Select(x => x.Transition.destinationState)
                .Distinct();

        // The wind-up waits for this event to launch the jump; without it, the jump waits for the Animator wait
        // timeout (locomotion then cancels it).
        static void CheckJumpLaunchEvent(AnimatorCheckContext context, AnimatorState windUp)
        {
            var clips = ClipsIn(windUp.motion)
                .Select(context.Resolved.ResolveClip)
                .Distinct()
                .ToArray();

            if (clips.Length == 0 || clips.Any(JumpLaunchEvents.Has))
                return;

            var names = string.Join(", ", clips.Select(x => $"'{x.name}'"));
            var overrideNote = context.Resolved.IsOverride ? " (as the override controller has it)" : string.Empty;

            context.Error(
                CheckFindingKind.MissingJumpLaunchEvent,
                $"The jump wind-up '{windUp.name}' plays {names}{overrideNote}, which has no " +
                $"'{JumpLaunchEvents.FunctionName}' animation event, so its jumps never launch " +
                "on time.",
                windUp);
        }

        static IEnumerable<AnimationClip> ClipsIn(Motion motion)
        {
            switch (motion)
            {
                case AnimationClip clip:
                    yield return clip;
                    break;
                case BlendTree tree:
                    foreach (var child in tree.children)
                    {
                        foreach (var nested in ClipsIn(child.motion))
                            yield return nested;
                    }

                    break;
            }
        }
    }
}
