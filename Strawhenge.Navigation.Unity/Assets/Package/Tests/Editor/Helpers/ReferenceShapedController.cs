using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // An in-memory controller shaped like the reference controller, and its parts (TestControllers.ReferenceShaped).
    sealed class ReferenceShapedController
    {
        public AnimatorController Controller { get; set; }

        public AnimatorStateMachine Root { get; set; }

        public AnimatorState Locomotion { get; set; }

        public AnimatorState Strafing { get; set; }

        public AnimatorStateMachine Pivot { get; set; }

        public AnimatorState PivotState { get; set; }

        public AnimatorStateMachine Landing { get; set; }

        public AnimatorState LandingState { get; set; }

        public AnimatorStateMachine Jumping { get; set; }

        public AnimatorState Airborne { get; set; }

        public AnimatorState WindUp { get; set; }
    }
}
