using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    // The reference clips' values (the development scene's Mixamo locomotion and Kevin Iglesias strafing), used
    // when a character has no clips settings.
    sealed class DefaultAnimationClipsSettings : IAnimationClipsSettings
    {
        internal const float WalkSpeed = 1.5f;
        internal const float RunSpeed = 5f;
        internal const float SprintSpeed = 8f;

        internal const float StrafeWalkSpeed = 1.898f;
        internal const float StrafeRunSpeed = 3.795f;
        internal const float MinimumWalkPlaybackSpeed = 0.33f;

        // The Kevin Iglesias strafe clips turn the legs round between Right and Back-Right (90° and 135°).
        internal const float StrafeBackwardLegsAngle = 120f;
        internal const float StrafeForwardLegsAngle = 105f;

        public static IAnimationClipsSettings Instance { get; } = new DefaultAnimationClipsSettings();

        DefaultAnimationClipsSettings()
        {
        }

        float IAnimationClipsSettings.WalkSpeed => WalkSpeed;

        float IAnimationClipsSettings.RunSpeed => RunSpeed;

        float IAnimationClipsSettings.SprintSpeed => SprintSpeed;

        float IAnimationClipsSettings.StrafeWalkSpeed => StrafeWalkSpeed;

        float IAnimationClipsSettings.StrafeRunSpeed => StrafeRunSpeed;

        float IAnimationClipsSettings.MinimumWalkPlaybackSpeed => MinimumWalkPlaybackSpeed;

        float IAnimationClipsSettings.StrafeBackwardLegsAngle => StrafeBackwardLegsAngle;

        float IAnimationClipsSettings.StrafeForwardLegsAngle => StrafeForwardLegsAngle;

        public float? StrafePhaseShift => null;

        public IReadOnlyList<IPivotCycleOffset> PivotCycleOffsets => Array.Empty<IPivotCycleOffset>();
    }
}
