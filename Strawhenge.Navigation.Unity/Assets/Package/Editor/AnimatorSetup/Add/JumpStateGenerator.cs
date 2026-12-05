using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using Strawhenge.Common.Unity.Editor.Helpers;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Adds a jump wind-up to the navigation layer: a state in the Jumping sub-state machine (or one per planted
    // foot), entered on the 'Jump' trigger and its own Jump ID from both Locomotion and Strafing, going on to the
    // airborne state as its clip ends. Whether a jump plays while strafing is up to the settings (Jumps or Strafe
    // Jumps), not the controller. Its clip's OnJumpLaunch event launches the jump.
    static class JumpStateGenerator
    {
        const float StateSpacing = 60f;

        // Why the jump can't be added, or null: the navigation layer must have Locomotion, Strafing and the airborne
        // state in a Jumping sub-state machine, and neither Locomotion nor Strafing may already enter a jump on any
        // of the IDs.
        public static string FindProblem(AnimatorController controller, IReadOnlyCollection<int> ids)
        {
            var layout = NavigationAnimatorLayout.Find(controller);

            if (layout.Locomotion == null || layout.Strafing == null || layout.Airborne == null ||
                layout.Jumping == null)
            {
                return $"'{controller.name}' has no navigation layer (Locomotion, Strafing and a Jumping sub-state " +
                       "machine with the airborne state). Build one with the Navigation Animator Layer tool first.";
            }

            if (ids.Distinct().Count() < ids.Count)
                return "Each foot's version needs its own jump ID.";

            return FindUsedId(layout.Locomotion, ids) ?? FindUsedId(layout.Strafing, ids);
        }

        // The states added: one, or the right-foot then the left-foot version.
        public static IReadOnlyList<AnimatorState> AddJump(AnimatorController controller, AddJumpArgs args)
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

        static string FindUsedId(AnimatorState source, IReadOnlyCollection<int> ids)
        {
            foreach (var transition in source.transitions)
            {
                if (AnimatorConditions.TryGetId(transition, AnimatorParameters.JumpId, out var id) &&
                    ids.Contains(id))
                {
                    var destination = transition.destinationState != null
                        ? transition.destinationState.name
                        : "another state";
                    return $"'{source.name}' already enters '{destination}' on Jump ID {id}.";
                }
            }

            return null;
        }

        static AnimatorState AddState(
            NavigationAnimatorLayout layout,
            string name,
            int id,
            bool mirror,
            AddJumpArgs args)
        {
            var position = new Vector3(0f, StateSpacing * layout.Jumping.states.Length);
            var state = layout.Jumping.AddState(layout.Jumping.MakeUniqueStateName(name), position);
            state.motion = args.Clip;
            state.mirror = mirror;
            state.speed = args.Speed;
            state.tag = GeneratedStateTags.Jump;

            AddEnter(layout.Locomotion, state, id, args);
            AddEnter(layout.Strafing, state, id, args);

            var launched = state.AddTransition(layout.Airborne);
            launched.hasExitTime = true;
            launched.exitTime = args.ExitTime;
            launched.hasFixedDuration = true;
            launched.duration = args.TransitionDuration;

            return state;
        }

        static void AddEnter(AnimatorState source, AnimatorState windUp, int id, AddJumpArgs args)
        {
            var enter = source.AddTransition(windUp);
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = args.TransitionDuration;
            enter.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jump.Name);
            enter.AddCondition(AnimatorConditionMode.Equals, id, AnimatorParameters.JumpId.Name);
        }
    }
}
