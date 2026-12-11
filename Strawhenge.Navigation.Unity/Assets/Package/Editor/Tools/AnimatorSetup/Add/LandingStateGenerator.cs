using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a landing to the navigation layer, as the Animation contract needs it: a state in the Landing sub-state
    // machine, entered from Any State while 'Landing' is set and on its Landing ID (with Can Transition To Self
    // off, so it doesn't restart every frame), leaving to Exit as its clip ends and straight away when 'Landing' is
    // cleared. Landings come from falling and from the jump states, hence Any State.
    static class LandingStateGenerator
    {
        const float StateSpacing = 60f;

        // Why the landing can't be added: false if it can. The navigation layer must have the Landing sub-state
        // machine, and nothing in it may already enter a landing on the ID.
        public static bool TryFindProblem(AnimatorController controller, int id, out string problem)
        {
            var layout = NavigationAnimatorLayout.Find(controller);

            if (!layout.Landing.HasSome())
            {
                problem = $"'{controller.name}' has no navigation layer (a landing sub-state machine). Build one " +
                          "with the Navigation Animator Layer tool first.";
                return true;
            }

            foreach (var walked in AnimatorControllerWalker.WalkTransitions(controller))
            {
                if (walked.LayerIndex == layout.LayerIndex &&
                    AnimatorConditions.TryGetId(walked.Transition, AnimatorParameters.LandingId, out var usedId) &&
                    usedId == id)
                {
                    problem = $"{walked.Describe()} is already for Landing ID {id}.";
                    return true;
                }
            }

            problem = null;
            return false;
        }

        public static AnimatorState AddLanding(AnimatorController controller, AddLandingArgs args)
        {
            if (TryFindProblem(controller, args.Id, out var problem))
                throw new System.InvalidOperationException(problem);

            var layout = NavigationAnimatorLayout.Find(controller);
            var root = controller.layers[layout.LayerIndex].stateMachine;

            // Found: TryFindProblem checked.
            layout.Landing.HasSome(out var landing);

            var position = new Vector3(300f, StateSpacing * landing.states.Length);
            var state = landing.AddState(landing.MakeUniqueStateName(args.Name), position);
            state.motion = args.Clip;
            state.speed = args.Speed;
            state.tag = GeneratedStateTags.Landing;

            var enter = root.AddAnyStateTransition(state);
            enter.canTransitionToSelf = false;
            SetTiming(enter, args.TransitionDuration);
            enter.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Landing.Name);
            enter.AddCondition(AnimatorConditionMode.Equals, args.Id, AnimatorParameters.LandingId.Name);

            var end = state.AddExitTransition();
            SetTiming(end, args.TransitionDuration);
            end.hasExitTime = true;
            end.exitTime = args.ExitTime;

            var stop = state.AddExitTransition();
            SetTiming(stop, args.StopDuration);
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Landing.Name);

            return state;
        }

        static void SetTiming(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
        }
    }
}
