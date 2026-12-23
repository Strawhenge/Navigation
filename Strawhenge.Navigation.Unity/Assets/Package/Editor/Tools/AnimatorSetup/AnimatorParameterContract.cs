using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using System.Collections.Generic;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // Every parameter MovementAnimationSyncScript sets (AnimatorParameters), with the type and default value a
    // controller needs for it. The one list the setup tools create, fix and check parameters from.
    static class AnimatorParameterContract
    {
        public static IReadOnlyList<AnimatorParameterDefinition> Parameters { get; } = new[]
        {
            Float(AnimatorParameters.MoveSpeed),
            Float(AnimatorParameters.MoveAnimationSpeed, defaultValue: 1f),
            Float(AnimatorParameters.LocomotionGait),
            Float(AnimatorParameters.StrafeGaitX),
            Float(AnimatorParameters.StrafeGaitY),
            Float(AnimatorParameters.StrafeAnimationSpeed, defaultValue: 1f),
            Float(AnimatorParameters.StrafeLegs),
            Float(AnimatorParameters.LocomotionCycleOffset),
            Float(AnimatorParameters.StrafeCycleOffset),
            Bool(AnimatorParameters.Strafing),
            Float(AnimatorParameters.StrafeX),
            Float(AnimatorParameters.StrafeY),
            Bool(AnimatorParameters.Falling),
            Trigger(AnimatorParameters.Jump),
            Int(AnimatorParameters.JumpId),
            Bool(AnimatorParameters.Jumping),
            Bool(AnimatorParameters.Pivoting),
            Int(AnimatorParameters.PivotId),
            Bool(AnimatorParameters.Landing),
            Int(AnimatorParameters.LandingId)
        };

        // Adds the parameters the controller is missing, with their default values. One it already has with another
        // type is left as it is (the checker reports it).
        public static void Ensure(AnimatorController controller) => controller.EnsureParameters(Parameters);

        static AnimatorParameterDefinition Float(AnimatorParameter parameter, float defaultValue = 0f) =>
            AnimatorParameterDefinition.Float(parameter, defaultValue);

        static AnimatorParameterDefinition Bool(AnimatorParameter parameter) =>
            AnimatorParameterDefinition.Bool(parameter);

        static AnimatorParameterDefinition Int(AnimatorParameter parameter) =>
            AnimatorParameterDefinition.Int(parameter);

        static AnimatorParameterDefinition Trigger(AnimatorParameter parameter) =>
            AnimatorParameterDefinition.Trigger(parameter);
    }
}
