namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // Which direction's clip goes where on each ring of a Strafing tree. A single tree has every direction in its own
    // place. For strafe clips that turn the legs round going backwards, Strafing splits into two trees on
    // 'Strafe Legs' (StrafeLegs), so a forward step never blends with a backward one:
    // - forward legs: forward, the forward diagonals and the sides, with each side's clip again on its back diagonal;
    // - backward legs: back and the back diagonals, with each back diagonal's clip again on its side.
    // The sync script only changes legs between the side and the back diagonal, so the repeats cover the directions
    // each tree is played at, blending same-legged clips.
    static class StrafeLegsChildren
    {
        public static readonly (StrafeDirection position, StrafeDirection clipOf)[] Single =
        {
            (StrafeDirection.Forward, StrafeDirection.Forward),
            (StrafeDirection.ForwardRight, StrafeDirection.ForwardRight),
            (StrafeDirection.Right, StrafeDirection.Right),
            (StrafeDirection.BackRight, StrafeDirection.BackRight),
            (StrafeDirection.Back, StrafeDirection.Back),
            (StrafeDirection.BackLeft, StrafeDirection.BackLeft),
            (StrafeDirection.Left, StrafeDirection.Left),
            (StrafeDirection.ForwardLeft, StrafeDirection.ForwardLeft)
        };

        public static readonly (StrafeDirection position, StrafeDirection clipOf)[] ForwardLegs =
        {
            (StrafeDirection.Forward, StrafeDirection.Forward),
            (StrafeDirection.ForwardRight, StrafeDirection.ForwardRight),
            (StrafeDirection.Right, StrafeDirection.Right),
            (StrafeDirection.BackRight, StrafeDirection.Right),
            (StrafeDirection.BackLeft, StrafeDirection.Left),
            (StrafeDirection.Left, StrafeDirection.Left),
            (StrafeDirection.ForwardLeft, StrafeDirection.ForwardLeft)
        };

        public static readonly (StrafeDirection position, StrafeDirection clipOf)[] BackwardLegs =
        {
            (StrafeDirection.Right, StrafeDirection.BackRight),
            (StrafeDirection.BackRight, StrafeDirection.BackRight),
            (StrafeDirection.Back, StrafeDirection.Back),
            (StrafeDirection.BackLeft, StrafeDirection.BackLeft),
            (StrafeDirection.Left, StrafeDirection.BackLeft)
        };
    }
}
