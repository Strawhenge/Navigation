using FunctionalUtilities;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // Looks through every layer of a controller, nested sub-state machines included, for the parts
    // NavigationAnimatorLayout describes.
    sealed class NavigationAnimatorLayoutSearch
    {
        readonly AnimatorControllerLayer[] _layers;
        readonly List<AnimatorLayoutProblem> _problems = new();
        readonly List<LayerItem<AnimatorState>> _locomotion = new();
        readonly List<LayerItem<AnimatorState>> _strafing = new();
        readonly List<LayerItem<AnimatorStateMachine>> _pivot = new();
        readonly List<LayerItem<AnimatorStateMachine>> _landing = new();
        readonly Dictionary<AnimatorState, AnimatorStateMachine> _parents = new();

        public NavigationAnimatorLayoutSearch(AnimatorController controller)
        {
            _layers = controller.layers;
        }

        public NavigationAnimatorLayout Run()
        {
            for (var i = 0; i < _layers.Length; i++)
            {
                var root = _layers[i].stateMachine;
                if (root != null)
                    Search(i, root, root);
            }

            var locomotion = OnlyOne(
                _locomotion,
                AnimatorLayoutPart.Locomotion,
                $"No Locomotion state: no state has a {nameof(CycleSyncStateMachineBehaviour)} set to Locomotion.",
                $"More than one state has a {nameof(CycleSyncStateMachineBehaviour)} set to Locomotion");

            var strafing = OnlyOne(
                _strafing,
                AnimatorLayoutPart.Strafing,
                $"No Strafing state: no state has a {nameof(CycleSyncStateMachineBehaviour)} set to Strafing.",
                $"More than one state has a {nameof(CycleSyncStateMachineBehaviour)} set to Strafing");

            var pivot = OnlyOne(
                _pivot,
                AnimatorLayoutPart.Pivot,
                $"No pivot sub-state machine: none has a {nameof(PivotStateMachineBehaviour)}.",
                $"More than one sub-state machine has a {nameof(PivotStateMachineBehaviour)}");

            var landing = OnlyOne(
                _landing,
                AnimatorLayoutPart.Landing,
                $"No landing sub-state machine: none has a {nameof(LandingStateMachineBehaviour)}.",
                $"More than one sub-state machine has a {nameof(LandingStateMachineBehaviour)}");

            var layerIndex = (locomotion ?? strafing)?.LayerIndex ?? pivot?.LayerIndex ?? landing?.LayerIndex ?? 0;

            CheckLayer(locomotion, AnimatorLayoutPart.Locomotion, layerIndex);
            CheckLayer(strafing, AnimatorLayoutPart.Strafing, layerIndex);
            CheckLayer(pivot, AnimatorLayoutPart.Pivot, layerIndex);
            CheckLayer(landing, AnimatorLayoutPart.Landing, layerIndex);

            var (airborne, jumping) = FindAirborne(locomotion);

            return new NavigationAnimatorLayout(
                layerIndex,
                Part(locomotion?.Item),
                Part(strafing?.Item),
                Part(pivot?.Item),
                Part(landing?.Item),
                Part(airborne),
                Part(jumping),
                _problems);
        }

        // Unity's ==, so a missing object isn't a part.
        static Maybe<T> Part<T>(T found) where T : Object => found != null ? found : Maybe.None<T>();

        void Search(int layerIndex, AnimatorStateMachine root, AnimatorStateMachine stateMachine)
        {
            SearchStateMachineBehaviours(layerIndex, root, stateMachine);

            foreach (var child in stateMachine.states)
            {
                _parents[child.state] = stateMachine;
                SearchStateBehaviours(layerIndex, child.state);
            }

            foreach (var child in stateMachine.stateMachines)
                Search(layerIndex, root, child.stateMachine);
        }

        void SearchStateMachineBehaviours(int layerIndex, AnimatorStateMachine root, AnimatorStateMachine stateMachine)
        {
            AddSubStateMachine<PivotStateMachineBehaviour>(
                layerIndex, root, stateMachine, _pivot, AnimatorLayoutPart.Pivot);

            AddSubStateMachine<LandingStateMachineBehaviour>(
                layerIndex, root, stateMachine, _landing, AnimatorLayoutPart.Landing);
        }

        void AddSubStateMachine<TBehaviour>(
            int layerIndex,
            AnimatorStateMachine root,
            AnimatorStateMachine stateMachine,
            List<LayerItem<AnimatorStateMachine>> found,
            AnimatorLayoutPart part)
            where TBehaviour : StateMachineBehaviour
        {
            var count = stateMachine.behaviours.OfType<TBehaviour>().Count();
            if (count == 0)
                return;

            var behaviourName = typeof(TBehaviour).Name;

            if (stateMachine == root)
            {
                _problems.Add(new AnimatorLayoutProblem(
                    part,
                    AnimatorLayoutProblemKind.NotOnSubStateMachine,
                    $"The {behaviourName} on layer '{_layers[layerIndex].name}' is on the layer itself. " +
                    "It needs to be on a sub-state machine."));
                return;
            }

            if (count > 1)
            {
                _problems.Add(new AnimatorLayoutProblem(
                    part,
                    AnimatorLayoutProblemKind.Duplicate,
                    $"'{stateMachine.name}' has {count} {behaviourName}s. It needs one."));
            }

            found.Add(new LayerItem<AnimatorStateMachine>(layerIndex, stateMachine));
        }

        void SearchStateBehaviours(int layerIndex, AnimatorState state)
        {
            foreach (var behaviour in state.behaviours)
            {
                switch (behaviour)
                {
                    case PivotStateMachineBehaviour:
                        AddBehaviourOnStateProblem(AnimatorLayoutPart.Pivot, nameof(PivotStateMachineBehaviour), state);
                        break;
                    case LandingStateMachineBehaviour:
                        AddBehaviourOnStateProblem(
                            AnimatorLayoutPart.Landing, nameof(LandingStateMachineBehaviour), state);
                        break;
                    case CycleSyncStateMachineBehaviour cycleSync:
                        var found = cycleSync.State == CycleSyncState.Locomotion ? _locomotion : _strafing;
                        found.Add(new LayerItem<AnimatorState>(layerIndex, state));
                        break;
                }
            }
        }

        void AddBehaviourOnStateProblem(AnimatorLayoutPart part, string behaviourName, AnimatorState state)
        {
            _problems.Add(new AnimatorLayoutProblem(
                part,
                AnimatorLayoutProblemKind.NotOnSubStateMachine,
                $"A {behaviourName} is on the state '{state.name}'. It needs to be on a sub-state machine, as its " +
                "end is only reported when a sub-state machine is left."));
        }

        LayerItem<T> OnlyOne<T>(
            List<LayerItem<T>> found,
            AnimatorLayoutPart part,
            string missingMessage,
            string duplicateMessage)
            where T : Object
        {
            if (found.Count == 0)
            {
                _problems.Add(new AnimatorLayoutProblem(part, AnimatorLayoutProblemKind.Missing, missingMessage));
                return null;
            }

            if (found.Count > 1)
            {
                var names = string.Join(", ", found.Select(x => $"'{x.Item.name}'"));
                _problems.Add(new AnimatorLayoutProblem(
                    part,
                    AnimatorLayoutProblemKind.Duplicate,
                    $"{duplicateMessage}: {names}. The first is used."));
            }

            return found[0];
        }

        void CheckLayer<T>(LayerItem<T> found, AnimatorLayoutPart part, int layerIndex) where T : Object
        {
            if (found == null || found.LayerIndex == layerIndex)
                return;

            _problems.Add(new AnimatorLayoutProblem(
                part,
                AnimatorLayoutProblemKind.OnAnotherLayer,
                $"'{found.Item.name}' is on layer '{_layers[found.LayerIndex].name}', not on layer " +
                $"'{_layers[layerIndex].name}' with the others."));
        }

        // The state Locomotion goes to when 'Jumping' is set, and the sub-state machine holding it.
        (AnimatorState airborne, AnimatorStateMachine jumping) FindAirborne(LayerItem<AnimatorState> locomotion)
        {
            if (locomotion == null)
                return (null, null);

            foreach (var transition in locomotion.Item.transitions)
            {
                if (!IsOnJumping(transition))
                    continue;

                if (transition.destinationStateMachine != null)
                    return (transition.destinationStateMachine.defaultState, transition.destinationStateMachine);

                if (transition.destinationState != null)
                    return (transition.destinationState, FindJumping(transition.destinationState, locomotion));
            }

            _problems.Add(new AnimatorLayoutProblem(
                AnimatorLayoutPart.Airborne,
                AnimatorLayoutProblemKind.Missing,
                $"No airborne state: '{locomotion.Item.name}' has no transition on " +
                $"'{AnimatorParameters.Jumping.Name}'."));

            return (null, null);
        }

        AnimatorStateMachine FindJumping(AnimatorState airborne, LayerItem<AnimatorState> locomotion)
        {
            var root = _layers[locomotion.LayerIndex].stateMachine;

            if (_parents.TryGetValue(airborne, out var parent) && parent != root)
                return parent;

            _problems.Add(new AnimatorLayoutProblem(
                AnimatorLayoutPart.Jumping,
                AnimatorLayoutProblemKind.Missing,
                $"The airborne state '{airborne.name}' isn't in a sub-state machine for the jumps to go in."));

            return null;
        }

        static bool IsOnJumping(AnimatorStateTransition transition)
        {
            foreach (var condition in transition.conditions)
            {
                if (condition.parameter == AnimatorParameters.Jumping.Name &&
                    condition.mode == AnimatorConditionMode.If)
                    return true;
            }

            return false;
        }
    }
}
