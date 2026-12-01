using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // A parameter the controller has, but with another type than the package needs.
    sealed class ParameterTypeMismatch
    {
        public ParameterTypeMismatch(
            string name,
            AnimatorControllerParameterType expectedType,
            AnimatorControllerParameterType actualType)
        {
            Name = name;
            ExpectedType = expectedType;
            ActualType = actualType;
        }

        public string Name { get; }

        public AnimatorControllerParameterType ExpectedType { get; }

        public AnimatorControllerParameterType ActualType { get; }

        public override string ToString() =>
            $"Parameter '{Name}' is {ActualType}, but needs to be {ExpectedType}.";
    }
}
