using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    static class StrafeDirections
    {
        const float Diagonal = 0.7071068f;

        public static readonly StrafeDirection[] All =
        {
            StrafeDirection.Forward,
            StrafeDirection.ForwardRight,
            StrafeDirection.Right,
            StrafeDirection.BackRight,
            StrafeDirection.Back,
            StrafeDirection.BackLeft,
            StrafeDirection.Left,
            StrafeDirection.ForwardLeft
        };

        // The direction on a ring of radius 1: x right, y forward.
        public static Vector2 ToVector(StrafeDirection direction) => direction switch
        {
            StrafeDirection.Forward => new Vector2(0f, 1f),
            StrafeDirection.ForwardRight => new Vector2(Diagonal, Diagonal),
            StrafeDirection.Right => new Vector2(1f, 0f),
            StrafeDirection.BackRight => new Vector2(Diagonal, -Diagonal),
            StrafeDirection.Back => new Vector2(0f, -1f),
            StrafeDirection.BackLeft => new Vector2(-Diagonal, -Diagonal),
            StrafeDirection.Left => new Vector2(-1f, 0f),
            _ => new Vector2(-Diagonal, Diagonal)
        };

        public static bool IsLeft(StrafeDirection direction) =>
            direction is StrafeDirection.Left or StrafeDirection.ForwardLeft or StrafeDirection.BackLeft;

        // The right-side direction a left-side one mirrors.
        public static StrafeDirection MirrorOf(StrafeDirection direction) => direction switch
        {
            StrafeDirection.Left => StrafeDirection.Right,
            StrafeDirection.ForwardLeft => StrafeDirection.ForwardRight,
            StrafeDirection.BackLeft => StrafeDirection.BackRight,
            _ => direction
        };
    }
}
