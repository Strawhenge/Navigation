using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Editor
{
    // What AnimatorParameterSetup.EnsureParameters did.
    sealed class ParameterSetupResult
    {
        public ParameterSetupResult(IReadOnlyList<string> added, IReadOnlyList<ParameterTypeMismatch> typeMismatches)
        {
            Added = added;
            TypeMismatches = typeMismatches;
        }

        // The names of the parameters it added.
        public IReadOnlyList<string> Added { get; }

        // Parameters the controller already had with another type, left as they were.
        public IReadOnlyList<ParameterTypeMismatch> TypeMismatches { get; }
    }
}
