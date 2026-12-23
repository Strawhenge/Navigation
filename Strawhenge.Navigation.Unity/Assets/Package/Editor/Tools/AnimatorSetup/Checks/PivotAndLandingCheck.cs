using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // How pivot and landing states are entered and left (the Animation contract), and IDs entered twice.
    static class PivotAndLandingCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            var layout = context.Layout;

            if (layout.Pivot.HasSome(out var pivot))
                CheckStopTransitions(context, pivot, AnimatorParameters.Pivoting, "pivot");

            if (layout.Landing.HasSome(out var landing))
                CheckStopTransitions(context, landing, AnimatorParameters.Landing, "landing");

            CheckAnyStateTransitions(context);

            CheckSameIdTwice(context, AnimatorParameters.PivotId);
            CheckSameIdTwice(context, AnimatorParameters.JumpId);
            CheckSameIdTwice(context, AnimatorParameters.LandingId);
        }

        // Each state needs a transition to Exit on its flag false, without exit time, so one that's no longer
        // wanted stops straight away rather than playing to its end.
        static void CheckStopTransitions(
            AnimatorCheckContext context,
            AnimatorStateMachine stateMachine,
            AnimatorParameter flag,
            string kind)
        {
            foreach (var state in AnimatorControllerWalker.States(stateMachine))
            {
                var canStop = state.transitions.Any(x =>
                    x.isExit && !x.hasExitTime && AnimatorConditions.Has(x, flag, AnimatorConditionMode.IfNot));

                if (canStop)
                    continue;

                context.Error(
                    CheckFindingKind.MissingStopTransition,
                    $"The {kind} state '{state.name}' has no transition to Exit when '{flag.Name}' is false " +
                    $"(without exit time), so a {kind} that's cancelled plays to its end.",
                    state);
            }
        }

        // Pivots from Any State would restart every frame while 'Pivoting' is set; landings from Any State that can
        // transition to themselves would restart every frame while 'Landing' is set.
        static void CheckAnyStateTransitions(AnimatorCheckContext context)
        {
            var layout = context.Layout;

            foreach (var walked in context.Transitions)
            {
                if (walked.Source != TransitionSource.AnyState ||
                    walked.Transition is not AnimatorStateTransition transition)
                    continue;

                if (layout.Pivot.HasSome(out var pivot) && Enters(transition, pivot))
                {
                    context.Error(
                        CheckFindingKind.PivotFromAnyState,
                        $"{walked.Describe()} enters a pivot from Any State, so the pivot restarts every frame " +
                        $"while '{AnimatorParameters.Pivoting.Name}' is set. Enter pivots from Locomotion.",
                        walked.Context);
                }

                if (layout.Landing.HasSome(out var landing) && Enters(transition, landing) &&
                    transition.canTransitionToSelf)
                {
                    context.Error(
                        CheckFindingKind.LandingCanTransitionToSelf,
                        $"{walked.Describe()} has Can Transition To Self on, so the landing restarts every frame " +
                        $"while '{AnimatorParameters.Landing.Name}' is set. Turn it off.",
                        walked.Context);
                }
            }
        }

        // Two states entered from the same place on the same ID: only the first transition Unity finds plays.
        static void CheckSameIdTwice(AnimatorCheckContext context, AnimatorParameter idParameter)
        {
            var destinationsBySourceAndId = new Dictionary<(Object, TransitionSource, int), List<Object>>();
            var walkedBySourceAndId = new Dictionary<(Object, TransitionSource, int), WalkedTransition>();

            foreach (var walked in context.Transitions)
            {
                var destination = Destination(walked.Transition);

                if (destination == null || !AnimatorConditions.TryGetId(walked.Transition, idParameter, out var id))
                    continue;

                var key = (walked.Context, walked.Source, id);

                if (!destinationsBySourceAndId.TryGetValue(key, out var destinations))
                {
                    destinations = new List<Object>();
                    destinationsBySourceAndId[key] = destinations;
                    walkedBySourceAndId[key] = walked;
                }

                if (!destinations.Contains(destination))
                    destinations.Add(destination);
            }

            foreach (var entry in destinationsBySourceAndId.Where(x => x.Value.Count > 1))
            {
                var walked = walkedBySourceAndId[entry.Key];
                var names = string.Join(", ", entry.Value.Select(x => $"'{x.name}'"));

                context.Warning(
                    CheckFindingKind.SameIdTwice,
                    $"{walked.SourceName} enters {names} on {idParameter.Name} {entry.Key.Item3}. Only one of them " +
                    "can play: give each its own ID.",
                    walked.Context);
            }
        }

        static bool Enters(AnimatorTransitionBase transition, AnimatorStateMachine stateMachine)
        {
            if (transition.destinationState != null)
                return AnimatorControllerWalker.States(stateMachine).Contains(transition.destinationState);

            return transition.destinationStateMachine != null &&
                   AnimatorControllerWalker.StateMachines(stateMachine).Contains(transition.destinationStateMachine);
        }

        static Object Destination(AnimatorTransitionBase transition) =>
            transition.destinationState != null
                ? transition.destinationState
                : transition.destinationStateMachine;
    }
}
