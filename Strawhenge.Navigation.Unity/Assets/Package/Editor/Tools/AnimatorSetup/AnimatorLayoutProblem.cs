namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // Something NavigationAnimatorLayout found wrong with a part of a controller, with a message for the user.
    sealed class AnimatorLayoutProblem
    {
        public AnimatorLayoutProblem(AnimatorLayoutPart part, AnimatorLayoutProblemKind kind, string message)
        {
            Part = part;
            Kind = kind;
            Message = message;
        }

        public AnimatorLayoutPart Part { get; }

        public AnimatorLayoutProblemKind Kind { get; }

        public string Message { get; }

        public override string ToString() => Message;
    }
}
