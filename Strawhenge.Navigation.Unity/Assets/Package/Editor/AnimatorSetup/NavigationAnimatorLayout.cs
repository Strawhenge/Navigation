using System.Collections.Generic;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor
{
    // The parts of a controller the package works with, found by their behaviours rather than their names, so they
    // can be renamed and moved into other sub-state machines:
    // - Locomotion and Strafing: the states with a CycleSyncStateMachineBehaviour for each;
    // - Pivot and Landing: the sub-state machines with a PivotStateMachineBehaviour / LandingStateMachineBehaviour;
    // - Airborne: the state Locomotion goes to on 'Jumping', and Jumping, the sub-state machine it's in.
    // A part that's missing is null, and every part that's missing, duplicated or misplaced is in Problems. With
    // duplicates, the first found is used.
    sealed class NavigationAnimatorLayout
    {
        public NavigationAnimatorLayout(
            int layerIndex,
            AnimatorState locomotion,
            AnimatorState strafing,
            AnimatorStateMachine pivot,
            AnimatorStateMachine landing,
            AnimatorState airborne,
            AnimatorStateMachine jumping,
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

        public AnimatorState Locomotion { get; }

        public AnimatorState Strafing { get; }

        public AnimatorStateMachine Pivot { get; }

        public AnimatorStateMachine Landing { get; }

        public AnimatorState Airborne { get; }

        // Null when the airborne state is in the layer's root state machine.
        public AnimatorStateMachine Jumping { get; }

        public IReadOnlyList<AnimatorLayoutProblem> Problems { get; }

        public static NavigationAnimatorLayout Find(AnimatorController controller) =>
            new NavigationAnimatorLayoutSearch(controller).Run();
    }
}
