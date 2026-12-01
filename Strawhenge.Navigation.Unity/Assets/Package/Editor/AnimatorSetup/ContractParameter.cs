using Strawhenge.Common.Unity;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // One of the parameters MovementAnimationSyncScript sets, with the type and default value a controller needs.
    sealed class ContractParameter
    {
        public ContractParameter(AnimatorParameter parameter, AnimatorControllerParameterType type, float defaultFloat)
        {
            Name = parameter.Name;
            Type = type;
            DefaultFloat = defaultFloat;
        }

        public string Name { get; }

        public AnimatorControllerParameterType Type { get; }

        // Only used for floats.
        public float DefaultFloat { get; }

        public AnimatorControllerParameter Create() => new()
        {
            name = Name,
            type = Type,
            defaultFloat = DefaultFloat
        };
    }
}
