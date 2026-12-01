using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // A jump wind-up for JumpStateGenerator: one state, or one per planted foot (the second a mirrored copy).
    sealed class AddJumpArgs
    {
        public const float DefaultTransitionDuration = 0.25f;
        public const float DefaultExitTime = 0.75f;

        // The state's name; a pair adds ' Right Planted' and ' Left Planted'.
        public string Name { get; set; }

        // Needs an OnJumpLaunch animation event where the character leaves the ground (JumpLaunchEvents).
        public AnimationClip Clip { get; set; }

        // The jump's ID; for a pair, the right-foot version's.
        public int Id { get; set; }

        // The left-foot version's ID, for a pair; null for one state, played for either foot.
        public int? LeftFootPlantedId { get; set; }

        // For a pair: the clip pushes off with the left foot planted, so the right-foot version is the mirrored one.
        public bool ClipStartsOnLeftFoot { get; set; }

        public float Speed { get; set; } = 1f;

        // Into the wind-up, and from it to the airborne state (seconds).
        public float TransitionDuration { get; set; } = DefaultTransitionDuration;

        // When the wind-up goes on to the airborne state (normalized).
        public float ExitTime { get; set; } = DefaultExitTime;

        public bool IsPair => LeftFootPlantedId.HasValue;
    }
}
