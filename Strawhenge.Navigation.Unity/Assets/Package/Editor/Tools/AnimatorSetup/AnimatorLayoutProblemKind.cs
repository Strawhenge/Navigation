namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // What's wrong with a part of a controller that NavigationAnimatorLayout looks for.
    enum AnimatorLayoutProblemKind
    {
        Missing,
        Duplicate,
        NotOnSubStateMachine,
        OnAnotherLayer
    }
}
