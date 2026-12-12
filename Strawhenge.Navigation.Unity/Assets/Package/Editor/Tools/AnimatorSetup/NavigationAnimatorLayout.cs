using FunctionalUtilities;
using System.Collections.Generic;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // The parts of a controller the package works with, found by their behaviours rather than their names, so they
    // can be renamed and moved into other sub-state machines:
    // - Locomotion and Strafing: the states with a CycleSyncStateMachineBehaviour for each;
    // - Pivot and Landing: the sub-state machines with a PivotStateMachineBehaviour / LandingStateMachineBehaviour;
    // - Airborne: the state Locomotion goes to on 'Jumping', and Jumping, the sub-state machine it's in.
    // A part that's missing is None, and every part that's missing, duplicated or misplaced is in Problems. With
    // duplicates, the first found is used.
    sealed class NavigationAnimatorLayout
    {
        public NavigationAnimatorLayout(
            int layerIndex,
            Maybe<AnimatorState> locomotion,
            Maybe<AnimatorState> strafing,
            Maybe<AnimatorStateMachine> pivot,
            Maybe<AnimatorStateMachine> landing,
            Maybe<AnimatorState> airborne,
            Maybe<AnimatorStateMachine> jumping,
            IReadOnlyList<AnimatorLayoutProblem> problems)
        {
            LayerIndex = layerIndex;
            Locomotion = locomotion;
            Strafing = strafing;
            Pivot = pivot;
            Landing = landing;
            Airborne = airborne;
            Jumping = jumping;
            Problems = problems;
        }

        // The layer the parts are on: Locomotion's (or, without it, the first part found's).
        public int LayerIndex { get; }

        public Maybe<AnimatorState> Locomotion { get; }

        public Maybe<AnimatorState> Strafing { get; }

        public Maybe<AnimatorStateMachine> Pivot { get; }

        public Maybe<AnimatorStateMachine> Landing { get; }

        public Maybe<AnimatorState> Airborne { get; }

        // None when the airborne state is in the layer's root state machine.
        public Maybe<AnimatorStateMachine> Jumping { get; }

        public IReadOnlyList<AnimatorLayoutProblem> Problems { get; }

        public static NavigationAnimatorLayout Find(AnimatorController controller) =>
            new NavigationAnimatorLayoutSearch(controller).Run();
    }
}
