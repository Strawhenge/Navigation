using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // The clips for a navigation layer (NavigationLayerGenerator). Any can be left out: its state or blend tree
    // child is left empty, for the user to fill in (the checker lists them).
    sealed class NavigationLayerArgs
    {
        public AnimationClip Idle { get; set; }

        public AnimationClip Walk { get; set; }

        public AnimationClip Run { get; set; }

        public AnimationClip Sprint { get; set; }

        public AnimationClip Airborne { get; set; }

        public AnimationClip Falling { get; set; }

        public AnimationClip StrafeIdle { get; set; }

        public StrafeRingClips StrafeWalk { get; set; } = new();

        public StrafeRingClips StrafeRun { get; set; } = new();

        // Strafing's idle, walk forward and run forward are Locomotion's idle, walk and run, in place of StrafeIdle
        // and the rings' forward clips.
        public bool StrafeUsesLocomotionClips { get; set; }

        // Strafing's left, forward-left and back-left are its right, forward-right and back-right clips mirrored, in
        // place of the rings' left-side clips.
        public bool MirrorStrafeLeft { get; set; }

        // For strafe clips that turn the legs round going backwards: Strafing splits into a forward-legs and a
        // backward-legs tree on 'Strafe Legs' (StrafeLegsChildren), so their steps never blend for long.
        public bool StrafeLegsTurnRound { get; set; }
    }
}
