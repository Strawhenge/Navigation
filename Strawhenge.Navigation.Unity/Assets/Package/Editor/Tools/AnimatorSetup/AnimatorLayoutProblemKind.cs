namespace Strawhenge.Navigation.Unity.Editor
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
