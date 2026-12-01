using System;
using System.Collections.Generic;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Gives a controller the parameters MovementAnimationSyncScript sets. In place of Common's
    // AnimatorControllerExtensions.EnsureParametersExist, which skips a parameter that exists with another type
    // without saying so. TODO: Move the improvement to Common.
    static class AnimatorParameterSetup
    {
        // Adds the parameters the controller is missing, with their default values. One it already has with another
        // type is left as it is (changing it could break the controller's own transitions) and reported instead.
        public static ParameterSetupResult EnsureParameters(AnimatorController controller)
        {
            var existing = controller.parameters;
            var added = new List<string>();
            var typeMismatches = new List<ParameterTypeMismatch>();

            foreach (var parameter in AnimatorParameterContract.Parameters)
            {
                var match = Array.Find(existing, x => x.name == parameter.Name);

                if (match == null)
                {
                    controller.AddParameter(parameter.Create());
                    added.Add(parameter.Name);
                }
                else if (match.type != parameter.Type)
                {
                    typeMismatches.Add(new ParameterTypeMismatch(parameter.Name, parameter.Type, match.type));
                }
            }

            return new ParameterSetupResult(added, typeMismatches);
        }
    }
}
