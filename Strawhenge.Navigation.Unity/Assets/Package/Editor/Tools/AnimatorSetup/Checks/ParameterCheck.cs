using System;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The parameters MovementAnimationSyncScript sets, and conditions on parameters that don't exist.
    static class ParameterCheck
    {
        // Set before foot variants gave each foot's version of a pivot or jump its own ID.
        const string RightFootPlanted = "Right Foot Planted";

        public static void Run(AnimatorCheckContext context)
        {
            var parameters = context.Controller.parameters;

            foreach (var expected in AnimatorParameterContract.Parameters)
            {
                var parameter = Array.Find(parameters, x => x.name == expected.Name);

                if (parameter == null)
                {
                    context.Error(
                        CheckFindingKind.MissingParameter,
                        $"Parameter '{expected.Name}' ({expected.Type}) is missing.",
                        context.Controller);
                }
                else if (parameter.type != expected.Type)
                {
                    context.Error(
                        CheckFindingKind.WrongParameterType,
                        $"Parameter '{expected.Name}' is {parameter.type}, but needs to be {expected.Type}.",
                        context.Controller);
                }
            }

            if (Array.Exists(parameters, x => x.name == RightFootPlanted))
            {
                context.Warning(
                    CheckFindingKind.LeftoverParameter,
                    $"Parameter '{RightFootPlanted}' is no longer set: each foot's version of a pivot or jump has " +
                    "its own ID now. Remove it, and the conditions on it.",
                    context.Controller);
            }

            foreach (var walked in context.Transitions)
            {
                foreach (var condition in walked.Transition.conditions)
                {
                    if (condition.parameter == RightFootPlanted)
                    {
                        context.Warning(
                            CheckFindingKind.LeftoverParameter,
                            $"{walked.Describe()} has a condition on '{RightFootPlanted}', which is no longer set. " +
                            "Enter each foot's version on its own ID instead.",
                            walked.Context);
                    }
                    else if (!Array.Exists(parameters, x => x.name == condition.parameter))
                    {
                        context.Error(
                            CheckFindingKind.UnknownConditionParameter,
                            $"{walked.Describe()} has a condition on '{condition.parameter}', which isn't a " +
                            "parameter of the controller.",
                            walked.Context);
                    }
                }
            }
        }
    }
}
