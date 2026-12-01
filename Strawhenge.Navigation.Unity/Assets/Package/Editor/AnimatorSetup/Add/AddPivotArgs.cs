using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // A pivot for PivotStateGenerator: one state, or one per planted foot (the second a mirrored copy).
    sealed class AddPivotArgs
    {
        public const float DefaultTransitionDuration = 0.1f;
        public const float DefaultExitTime = 0.9f;

        // The state's name; a pair adds ' Right Planted' and ' Left Planted'.
        public string Name { get; set; }

        public AnimationClip Clip { get; set; }

        // The pivot's ID; for a pair, the right-foot version's.
        public int Id { get; set; }

        // The left-foot version's ID, for a pair; null for one state, played for either foot.
        public int? LeftFootPlantedId { get; set; }

        // For a pair: the clip starts with the left foot planted, so the right-foot version is the mirrored one.
        // By convention pivot clips start planted on the right foot.
        public bool ClipStartsOnLeftFoot { get; set; }

        public float Speed { get; set; } = 1f;

        public float TransitionDuration { get; set; } = DefaultTransitionDuration;

        // When the pivot leaves for Locomotion as its clip ends (normalized).
        public float ExitTime { get; set; } = DefaultExitTime;

        // Where Locomotion's cycle picks up after the clip as it is (0 to 1); the mirrored version's is 0.5 further
        // on. Null to add no LocomotionCycleOffsetStateMachineBehaviour (a standing pivot).
        public float? CycleOffset { get; set; }

        public bool IsPair => LeftFootPlantedId.HasValue;
    }
}
