using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Strawhenge.Common.Unity.Editor.Helpers;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Adds a pivot to the navigation layer, as the Animation contract needs it: a state in the Pivot sub-state
    // machine (or one per planted foot), entered from Locomotion while 'Pivoting' is set and on its own Pivot ID,
    // leaving to Exit as its clip ends and straight away when 'Pivoting' is cleared.
    static class PivotStateGenerator
    {
        const float StateSpacing = 60f;

        // Why the pivot can't be added, or null: the navigation layer must have Locomotion and the Pivot sub-state
        // machine, and Locomotion must not already enter a pivot on any of the IDs.
        public static string FindProblem(AnimatorController controller, IReadOnlyCollection<int> ids)
        {
            var layout = NavigationAnimatorLayout.Find(controller);

            if (layout.Locomotion == null || layout.Pivot == null)
            {
                return $"'{controller.name}' has no navigation layer (Locomotion and a pivot sub-state machine). " +
                       "Build one with the Navigation Animator Layer tool first.";
            }

            if (ids.Distinct().Count() < ids.Count)
                return "Each foot's version needs its own pivot ID.";

            foreach (var transition in layout.Locomotion.transitions)
            {
                if (AnimatorConditions.TryGetId(transition, AnimatorParameters.PivotId, out var id) &&
                    ids.Contains(id))
                {
                    var destination = transition.destinationState != null
                        ? transition.destinationState.name
                        : "another state";
                    return $"'{layout.Locomotion.name}' already enters '{destination}' on Pivot ID {id}.";
                }
            }

            return null;
        }

        // The states added: one, or the right-foot then the left-foot version.
        public static IReadOnlyList<AnimatorState> AddPivot(AnimatorController controller, AddPivotArgs args)
        {
            var ids = args.IsPair ? new[] { args.Id, args.LeftFootPlantedId.Value } : new[] { args.Id };
            var problem = FindProblem(controller, ids);
            if (problem != null)
                throw new System.InvalidOperationException(problem);

            var layout = NavigationAnimatorLayout.Find(controller);

            if (!args.IsPair)
                return new[] { AddState(layout, args.Name, args.Id, mirror: false, args) };

            return new[]
            {
                AddState(layout, FootVariantNames.RightPlanted(args.Name), args.Id, args.ClipStartsOnLeftFoot, args),
                AddState(layout, FootVariantNames.LeftPlanted(args.Name), args.LeftFootPlantedId.Value,
                    !args.ClipStartsOnLeftFoot, args)
            };
        }

        static AnimatorState AddState(
            NavigationAnimatorLayout layout,
            string name,
            int id,
            bool mirror,
            AddPivotArgs args)
        {
            var position = new Vector3(300f, StateSpacing * layout.Pivot.states.Length);
            var state = layout.Pivot.AddState(layout.Pivot.MakeUniqueStateName(name), position);
            state.motion = args.Clip;
            state.mirror = mirror;
            state.speed = args.Speed;
            state.tag = GeneratedStateTags.Pivot;

            var enter = layout.Locomotion.AddTransition(state);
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
