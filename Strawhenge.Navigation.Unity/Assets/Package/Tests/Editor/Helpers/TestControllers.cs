using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // Animator controllers for the setup tools' tests, built in memory. Destroy them in the test's tear-down.
    static class TestControllers
    {
        public const int PivotId = 3;
        public const int LandingId = 2;
        public const int JumpId = 4;

        // One layer with no states.
        public static AnimatorController Empty()
        {
            var controller = new AnimatorController { name = "Test Controller" };
            controller.AddLayer("Base Layer");
            return controller;
        }

        // Shaped like the reference controller: Locomotion and Strafing states with their cycle sync behaviours;
        // Pivot and Landing sub-state machines with their behaviours, a state each, entered from Locomotion and Any
        // State; a Jumping sub-state machine holding the airborne state (entered from Locomotion on 'Jumping') and a
        // wind-up (entered from Strafing on 'Jump').
        public static ReferenceShapedController ReferenceShaped()
        {
            var controller = Empty();
            var root = controller.layers[0].stateMachine;

            var locomotion = AddState(root, "Locomotion", CycleSyncState.Locomotion);
            root.defaultState = locomotion;
            var strafing = AddState(root, "Strafing", CycleSyncState.Strafing);

            var pivot = root.AddStateMachine("Pivot");
            pivot.AddStateMachineBehaviour<PivotStateMachineBehaviour>();
            var pivotState = pivot.AddState("Running Turn");
            var toPivot = locomotion.AddTransition(pivotState);
            toPivot.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Pivoting.Name);
            toPivot.AddCondition(AnimatorConditionMode.Equals, PivotId, AnimatorParameters.PivotId.Name);

            var landing = root.AddStateMachine("Landing");
            landing.AddStateMachineBehaviour<LandingStateMachineBehaviour>();
            var landingState = landing.AddState("Hard Landing");
            var toLanding = root.AddAnyStateTransition(landingState);
            toLanding.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Landing.Name);
            toLanding.AddCondition(AnimatorConditionMode.Equals, LandingId, AnimatorParameters.LandingId.Name);

            var jumping = root.AddStateMachine("Jumping");
            var airborne = jumping.AddState("Airborne");
            jumping.defaultState = airborne;
            var windUp = jumping.AddState("Begin Jump");
            locomotion.AddTransition(airborne).AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jumping.Name);
            var toWindUp = strafing.AddTransition(windUp);
            toWindUp.AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jump.Name);
            toWindUp.AddCondition(AnimatorConditionMode.Equals, JumpId, AnimatorParameters.JumpId.Name);
            windUp.AddTransition(airborne).hasExitTime = true;

            return new ReferenceShapedController
            {
                Controller = controller,
                Root = root,
                Locomotion = locomotion,
                Strafing = strafing,
                Pivot = pivot,
                PivotState = pivotState,
                Landing = landing,
                LandingState = landingState,
                Jumping = jumping,
                Airborne = airborne,
                WindUp = windUp
            };
        }

        // A state with a CycleSyncStateMachineBehaviour for Locomotion or Strafing.
        public static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, CycleSyncState cycleSync)
        {
            var state = stateMachine.AddState(name);
            state.AddStateMachineBehaviour<CycleSyncStateMachineBehaviour>().Set(cycleSync, 0f);
            return state;
        }
    }
}
