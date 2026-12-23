using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;

namespace Strawhenge.Navigation.Unity.Animation
{
    static class AnimatorParameters
    {
        internal static readonly AnimatorParameter MoveSpeed = new("Move Speed");
        internal static readonly AnimatorParameter MoveAnimationSpeed = new("Move Animation Speed");
        internal static readonly AnimatorParameter LocomotionGait = new("Locomotion Gait");
        internal static readonly AnimatorParameter LocomotionCycleOffset = new("Locomotion Cycle Offset");
        internal static readonly AnimatorParameter StrafeCycleOffset = new("Strafe Cycle Offset");
        internal static readonly AnimatorParameter Strafing = new("Strafing");
        internal static readonly AnimatorParameter StrafeX = new("Strafe X");
        internal static readonly AnimatorParameter StrafeY = new("Strafe Y");
        internal static readonly AnimatorParameter StrafeGaitX = new("Strafe Gait X");
        internal static readonly AnimatorParameter StrafeGaitY = new("Strafe Gait Y");
        internal static readonly AnimatorParameter StrafeAnimationSpeed = new("Strafe Animation Speed");
        internal static readonly AnimatorParameter StrafeLegs = new("Strafe Legs");
        internal static readonly AnimatorParameter Falling = new("Falling");
        internal static readonly AnimatorParameter Jump = new("Jump");
        internal static readonly AnimatorParameter JumpId = new("Jump ID");
        internal static readonly AnimatorParameter Jumping = new("Jumping");
        internal static readonly AnimatorParameter PivotId = new("Pivot ID");
        internal static readonly AnimatorParameter Pivoting = new("Pivoting");
        internal static readonly AnimatorParameter LandingId = new("Landing ID");
        internal static readonly AnimatorParameter Landing = new("Landing");
    }
}