using Strawhenge.Common.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Every parameter MovementAnimationSyncScript sets (AnimatorParameters), with the type and default value a
    // controller needs for it. The one list the setup tools create, fix and check parameters from.
    static class AnimatorParameterContract
    {
        public static IReadOnlyList<ContractParameter> Parameters { get; } = new[]
        {
            Float(AnimatorParameters.MoveSpeed),
            Float(AnimatorParameters.MoveAnimationSpeed, defaultValue: 1f),
            Float(AnimatorParameters.LocomotionGait),
            Float(AnimatorParameters.StrafeGaitX),
            Float(AnimatorParameters.StrafeGaitY),
            Float(AnimatorParameters.StrafeAnimationSpeed, defaultValue: 1f),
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

        static ContractParameter Float(AnimatorParameter parameter, float defaultValue = 0f) =>
            new(parameter, AnimatorControllerParameterType.Float, defaultValue);

        static ContractParameter Bool(AnimatorParameter parameter) =>
            new(parameter, AnimatorControllerParameterType.Bool, 0f);

        static ContractParameter Int(AnimatorParameter parameter) =>
            new(parameter, AnimatorControllerParameterType.Int, 0f);

        static ContractParameter Trigger(AnimatorParameter parameter) =>
            new(parameter, AnimatorControllerParameterType.Trigger, 0f);
    }
}
