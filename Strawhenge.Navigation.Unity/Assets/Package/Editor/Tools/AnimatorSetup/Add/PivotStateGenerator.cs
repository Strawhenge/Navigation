using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a pivot to the navigation layer, as the Animation contract needs it: a state in the Pivot sub-state
    // machine (or one per planted foot), entered from Locomotion while 'Pivoting' is set and on its own Pivot ID,
    // leaving to Exit as its clip ends and straight away when 'Pivoting' is cleared.
    static class PivotStateGenerator
    {
        const float StateSpacing = 60f;

        // Why the pivot can't be added: false if it can. The navigation layer must have Locomotion and the Pivot
        // sub-state machine, and Locomotion must not already enter a pivot on any of the IDs.
        public static bool TryFindProblem(
            AnimatorController controller,
            IReadOnlyCollection<int> ids,
            out string problem)
        {
            if (!TryGetParts(NavigationAnimatorLayout.Find(controller), out var parts))
            {
                problem = $"'{controller.name}' has no navigation layer (Locomotion and a pivot sub-state machine). " +
                          "Build one with the Navigation Animator Layer tool first.";
                return true;
            }

            if (ids.Distinct().Count() < ids.Count)
            {
                problem = "Each foot's version needs its own pivot ID.";
                return true;
            }

            foreach (var transition in parts.Locomotion.transitions)
            {
                if (AnimatorConditions.TryGetId(transition, AnimatorParameters.PivotId, out var id) &&
                    ids.Contains(id))
                {
                    var destination = transition.destinationState != null
                        ? transition.destinationState.name
                        : "another state";
                    problem = $"'{parts.Locomotion.name}' already enters '{destination}' on Pivot ID {id}.";
                    return true;
                }
            }

            problem = null;
            return false;
        }

        // The states added: one, or the right-foot then the left-foot version.
        public static IReadOnlyList<AnimatorState> AddPivot(AnimatorController controller, AddPivotArgs args)
        {
            var ids = args.LeftFootPlantedId.HasValue
                ? new[] { args.Id, args.LeftFootPlantedId.Value }
                : new[] { args.Id };

            if (TryFindProblem(controller, ids, out var problem))
                throw new System.InvalidOperationException(problem);

            // Found: TryFindProblem checked.
            TryGetParts(NavigationAnimatorLayout.Find(controller), out var parts);

            if (!args.LeftFootPlantedId.HasValue)
                return new[] { AddState(parts, args.Name, args.Id, mirror: false, args) };

            return new[]
            {
                AddState(parts, FootVariantNames.RightPlanted(args.Name), args.Id, args.ClipStartsOnLeftFoot, args),
                AddState(parts, FootVariantNames.LeftPlanted(args.Name), args.LeftFootPlantedId.Value,
                    !args.ClipStartsOnLeftFoot, args)
            };
        }

        // The parts a pivot goes between: false if either is missing.
        static bool TryGetParts(
            NavigationAnimatorLayout layout,
            out (AnimatorState Locomotion, AnimatorStateMachine Pivot) parts)
        {
            if (layout.Locomotion.HasSome(out var locomotion) && layout.Pivot.HasSome(out var pivot))
            {
                parts = (locomotion, pivot);
                return true;
            }

            parts = default;
            return false;
        }

        static AnimatorState AddState(
            (AnimatorState Locomotion, AnimatorStateMachine Pivot) parts,
            string name,
            int id,
            bool mirror,
            AddPivotArgs args)
        {
            var position = new Vector3(300f, StateSpacing * parts.Pivot.states.Length);
            var state = parts.Pivot.AddState(parts.Pivot.MakeUniqueStateName(name), position);
            state.motion = args.Clip;
            state.mirror = mirror;
            state.speed = args.Speed;
            state.tag = GeneratedStateTags.Pivot;

            var enter = parts.Locomotion.AddTransition(state);
            SetTiming(enter, args.TransitionDuration);
            enter.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Pivoting.Name);
            enter.AddCondition(AnimatorConditionMode.Equals, id, AnimatorParameters.PivotId.Name);

            var end = state.AddExitTransition();
            SetTiming(end, args.TransitionDuration);
            end.hasExitTime = true;
            end.exitTime = args.ExitTime;

            var stop = state.AddExitTransition();
            SetTiming(stop, args.TransitionDuration);
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Pivoting.Name);

            if (args.CycleOffset is float cycleOffset)
                AddCycleOffset(state, mirror ? Mathf.Repeat(cycleOffset + 0.5f, 1f) : cycleOffset);

            return state;
        }

        static void SetTiming(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
        }

        static void AddCycleOffset(AnimatorState state, float cycleOffset)
        {
            var behaviour = state.AddStateMachineBehaviour<LocomotionCycleOffsetStateMachineBehaviour>();

            var serializedBehaviour = new SerializedObject(behaviour);
            serializedBehaviour.FindProperty(LocomotionCycleOffsetStateMachineBehaviour.CycleOffsetFieldName)
                .floatValue = cycleOffset;
            serializedBehaviour.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}