using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a jump wind-up to the navigation layer: a state in the Jumping sub-state machine (or one per planted
    // foot), entered on the 'Jump' trigger and its own Jump ID from both Locomotion and Strafing, going on to the
    // airborne state as its clip ends. Whether a jump plays while strafing is up to the settings (Jumps or Strafe
    // Jumps), not the controller. Its clip's OnJumpLaunch event launches the jump.
    static class JumpStateGenerator
    {
        const float StateSpacing = 60f;

        // Why the jump can't be added: false if it can. The navigation layer must have Locomotion, Strafing and the
        // airborne state in a Jumping sub-state machine, and neither Locomotion nor Strafing may already enter a jump
        // on any of the IDs.
        public static bool TryFindProblem(
            AnimatorController controller,
            IReadOnlyCollection<int> ids,
            out string problem)
        {
            if (!TryGetParts(NavigationAnimatorLayout.Find(controller), out var parts))
            {
                problem = $"'{controller.name}' has no navigation layer (Locomotion, Strafing and a Jumping " +
                          "sub-state machine with the airborne state). Build one with the Navigation Animator Layer " +
                          "tool first.";
                return true;
            }

            if (ids.Distinct().Count() < ids.Count)
            {
                problem = "Each foot's version needs its own jump ID.";
                return true;
            }

            problem = FindUsedId(parts.Locomotion, ids) ?? FindUsedId(parts.Strafing, ids);
            return problem != null;
        }

        // The states added: one, or the right-foot then the left-foot version.
        public static IReadOnlyList<AnimatorState> AddJump(AnimatorController controller, AddJumpArgs args)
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

        // The parts a jump goes between: false if any is missing.
        static bool TryGetParts(
            NavigationAnimatorLayout layout,
            out (AnimatorState Locomotion, AnimatorState Strafing, AnimatorState Airborne, AnimatorStateMachine Jumping)
                parts)
        {
            if (layout.Locomotion.HasSome(out var locomotion) && layout.Strafing.HasSome(out var strafing) &&
                layout.Airborne.HasSome(out var airborne) && layout.Jumping.HasSome(out var jumping))
            {
                parts = (locomotion, strafing, airborne, jumping);
                return true;
            }

            parts = default;
            return false;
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
            (AnimatorState Locomotion, AnimatorState Strafing, AnimatorState Airborne, AnimatorStateMachine Jumping)
                parts,
            string name,
            int id,
            bool mirror,
            AddJumpArgs args)
        {
            var position = new Vector3(0f, StateSpacing * parts.Jumping.states.Length);
            var state = parts.Jumping.AddState(parts.Jumping.MakeUniqueStateName(name), position);
            state.motion = args.Clip;
            state.mirror = mirror;
            state.speed = args.Speed;
            state.tag = GeneratedStateTags.Jump;

            AddEnter(parts.Locomotion, state, id, args);
            AddEnter(parts.Strafing, state, id, args);

            var launched = state.AddTransition(parts.Airborne);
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