using System.Collections.Generic;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Goes through every state machine and transition in a controller, nested sub-state machines included.
    static class AnimatorControllerWalker
    {
        // Each layer's root state machine. Synced layers have none of their own.
        public static IEnumerable<AnimatorStateMachine> RootStateMachines(AnimatorController controller)
        {
            foreach (var layer in controller.layers)
            {
                if (layer.stateMachine != null)
                    yield return layer.stateMachine;
            }
        }

        // The state machine, then every sub-state machine in it, however deep.
        public static IEnumerable<AnimatorStateMachine> StateMachines(AnimatorStateMachine stateMachine)
        {
            yield return stateMachine;

            foreach (var child in stateMachine.stateMachines)
            {
                foreach (var nested in StateMachines(child.stateMachine))
                    yield return nested;
            }
        }

        // Every transition in the state machine and the ones nested in it: from Any State, from Entry, from each
        // state, and from each sub-state machine.
        public static IEnumerable<AnimatorTransitionBase> Transitions(AnimatorStateMachine root)
        {
            foreach (var stateMachine in StateMachines(root))
            {
                foreach (var transition in stateMachine.anyStateTransitions)
                    yield return transition;

                foreach (var transition in stateMachine.entryTransitions)
                    yield return transition;

                foreach (var child in stateMachine.states)
                {
                    foreach (var transition in child.state.transitions)
                        yield return transition;
                }

                foreach (var child in stateMachine.stateMachines)
                {
                    foreach (var transition in stateMachine.GetStateMachineTransitions(child.stateMachine))
                        yield return transition;
                }
            }
        }

        // Every transition in every layer.
        public static IEnumerable<AnimatorTransitionBase> Transitions(AnimatorController controller)
        {
            foreach (var root in RootStateMachines(controller))
            {
                foreach (var transition in Transitions(root))
                    yield return transition;
            }
        }

        // Every transition in every layer, with where it starts.
        public static IEnumerable<WalkedTransition> WalkTransitions(AnimatorController controller)
        {
            var layers = controller.layers;

            for (var i = 0; i < layers.Length; i++)
            {
                if (layers[i].stateMachine == null)
                    continue;

                foreach (var stateMachine in StateMachines(layers[i].stateMachine))
                {
                    foreach (var transition in stateMachine.anyStateTransitions)
                        yield return new WalkedTransition(i, stateMachine, TransitionSource.AnyState, null, transition);

                    foreach (var transition in stateMachine.entryTransitions)
                        yield return new WalkedTransition(i, stateMachine, TransitionSource.Entry, null, transition);

                    foreach (var child in stateMachine.states)
                    {
                        foreach (var transition in child.state.transitions)
                        {
                            yield return new WalkedTransition(
                                i, stateMachine, TransitionSource.State, child.state, transition);
                        }
                    }

                    foreach (var child in stateMachine.stateMachines)
                    {
                        foreach (var transition in stateMachine.GetStateMachineTransitions(child.stateMachine))
                        {
                            yield return new WalkedTransition(
                                i, stateMachine, TransitionSource.StateMachine, child.stateMachine, transition);
                        }
                    }
                }
            }
        }

        // Every state in the state machine and the ones nested in it.
        public static IEnumerable<AnimatorState> States(AnimatorStateMachine root)
        {
            foreach (var stateMachine in StateMachines(root))
            {
                foreach (var child in stateMachine.states)
                    yield return child.state;
            }
        }

        // The state machine a sub-state machine is in, searching from root; null if it isn't in root.
        public static AnimatorStateMachine FindParent(AnimatorStateMachine root, AnimatorStateMachine subStateMachine)
        {
            foreach (var stateMachine in StateMachines(root))
            {
                foreach (var child in stateMachine.stateMachines)
                {
                    if (child.stateMachine == subStateMachine)
                        return stateMachine;
                }
            }

            return null;
        }
    }
}
