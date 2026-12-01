using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // A transition found by AnimatorControllerWalker, with where it starts.
    sealed class WalkedTransition
    {
        public WalkedTransition(
            int layerIndex,
            AnimatorStateMachine owner,
            TransitionSource source,
            Object sourceObject,
            AnimatorTransitionBase transition)
        {
            LayerIndex = layerIndex;
            Owner = owner;
            Source = source;
            SourceObject = sourceObject;
            Transition = transition;
        }

        public int LayerIndex { get; }

        // The state machine the transition is stored in.
        public AnimatorStateMachine Owner { get; }

        public TransitionSource Source { get; }

        // The state or sub-state machine it starts from; null from Any State and Entry.
        public Object SourceObject { get; }

        public AnimatorTransitionBase Transition { get; }

        // The state it starts from, if it starts from a state.
        public AnimatorState SourceState => SourceObject as AnimatorState;

        // Something to select in the Editor to find the transition.
        public Object Context => SourceObject != null ? SourceObject : Owner;

        public string SourceName => Source switch
        {
            TransitionSource.AnyState => $"Any State ('{Owner.name}')",
            TransitionSource.Entry => $"Entry ('{Owner.name}')",
            _ => $"'{SourceObject.name}'"
        };

        public string DestinationName
        {
            get
            {
                if (Transition.destinationState != null)
                    return $"'{Transition.destinationState.name}'";

                if (Transition.destinationStateMachine != null)
                    return $"'{Transition.destinationStateMachine.name}'";

                return Transition.isExit ? "Exit" : "nothing";
            }
        }

        public string Describe() => $"The transition from {SourceName} to {DestinationName}";
    }
}
