using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using System.Linq;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Leaving a landing or a jump goes back to Strafing while 'Strafing' is set, rather than through Locomotion.
    // (Pivots never play while strafing.) The way back can be from the sub-state machine itself or from a state
    // inside it (as the reference controller's airborne and falling states do).
    static class ExitCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            var layout = context.Layout;

            if (!layout.Strafing.HasSome(out var strafing) || !context.LayerRoot.HasSome())
                return;

            if (layout.Landing.HasSome(out var landing))
                Check(context, landing, strafing);

            if (layout.Jumping.HasSome(out var jumping))
                Check(context, jumping, strafing);
        }

        static void Check(AnimatorCheckContext context, AnimatorStateMachine stateMachine, AnimatorState strafing)
        {
            var states = AnimatorControllerWalker.States(stateMachine).ToArray();
            var stateMachines = AnimatorControllerWalker.StateMachines(stateMachine).ToArray();

            var goesToStrafing = context.Transitions.Any(x =>
                (states.Contains(x.SourceState) || x.Source == TransitionSource.StateMachine &&
                    stateMachines.Contains(x.SourceObject)) &&
                x.Transition.destinationState == strafing &&
                AnimatorConditions.Has(x.Transition, AnimatorParameters.Strafing, AnimatorConditionMode.If));

            if (goesToStrafing)
                return;

            context.Warning(
                CheckFindingKind.ExitIgnoresStrafing,
                $"Nothing in '{stateMachine.name}' goes to '{strafing.name}' when " +
                $"'{AnimatorParameters.Strafing.Name}' is set, so a strafing character passes through Locomotion " +
                "first. Add a transition to Strafing on it, from the sub-state machine or the states that end it.",
                stateMachine);
        }
    }
}
