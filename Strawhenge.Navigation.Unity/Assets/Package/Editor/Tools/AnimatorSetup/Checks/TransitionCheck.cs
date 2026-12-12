using Strawhenge.Common.Unity.Editor.Helpers;
using System.Linq;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Transitions that go nowhere, normalized durations, and mixed Write Defaults.
    static class TransitionCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            foreach (var walked in context.Transitions)
            {
                var transition = walked.Transition;

                if (transition.destinationState == null &&
                    transition.destinationStateMachine == null &&
                    !transition.isExit)
                {
                    context.Warning(
                        CheckFindingKind.OrphanedTransition,
                        $"{walked.SourceName} has a transition that goes nowhere (its destination was deleted). " +
                        "Remove it.",
                        walked.Context);
                }

                if (transition is AnimatorStateTransition stateTransition &&
                    !stateTransition.hasFixedDuration &&
                    stateTransition.duration > 0f)
                {
                    context.Info(
                        CheckFindingKind.NormalizedDuration,
                        $"{walked.Describe()} has a normalized duration, so how long it blends depends on the " +
                        "clip's length. The reference controller uses fixed durations (seconds).",
                        walked.Context);
                }
            }

            CheckWriteDefaults(context);
        }

        // Unity blends states with and without Write Defaults badly, so a layer should use one or the other.
        static void CheckWriteDefaults(AnimatorCheckContext context)
        {
            if (!context.LayerRoot.HasSome(out var layerRoot))
                return;

            var states = AnimatorControllerWalker.States(layerRoot).ToArray();
            var on = states.Where(x => x.writeDefaultValues).ToArray();
            var off = states.Where(x => !x.writeDefaultValues).ToArray();

            if (on.Length == 0 || off.Length == 0)
                return;

            var fewer = on.Length < off.Length ? on : off;
            var names = string.Join(", ", fewer.Take(5).Select(x => $"'{x.name}'"));
            var more = fewer.Length > 5 ? $" and {fewer.Length - 5} more" : string.Empty;

            context.Warning(
                CheckFindingKind.MixedWriteDefaults,
                $"Some states have Write Defaults on and some off ({names}{more} differ from the rest). Use one " +
                "setting for the whole layer.",
                fewer[0]);
        }
    }
}
