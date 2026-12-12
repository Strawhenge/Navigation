using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Something the Animator controller checker found, with something to select to find it.
    sealed class CheckFinding
    {
        public CheckFinding(CheckSeverity severity, CheckFindingKind kind, string message, Object context)
        {
            Severity = severity;
            Kind = kind;
            Message = message;
            Context = context;
        }

        public CheckSeverity Severity { get; }

        public CheckFindingKind Kind { get; }

        public string Message { get; }

        // A state, state machine, controller or asset: always set, though it may have been deleted since.
        public Object Context { get; }

        public override string ToString() => $"{Severity} ({Kind}): {Message}";
    }
}
