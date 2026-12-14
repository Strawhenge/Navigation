using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    // Starts with DefaultAnimationClipsSettings' values, so each test sets only what it needs.
    sealed class FakeAnimationClipsSettings : IAnimationClipsSettings
    {
        static readonly IAnimationClipsSettings Defaults = DefaultAnimationClipsSettings.Instance;

        public float WalkSpeed { get; set; } = Defaults.WalkSpeed;
        public float RunSpeed { get; set; } = Defaults.RunSpeed;
        public float SprintSpeed { get; set; } = Defaults.SprintSpeed;
        public float StrafeWalkSpeed { get; set; } = Defaults.StrafeWalkSpeed;
        public float StrafeRunSpeed { get; set; } = Defaults.StrafeRunSpeed;
        public float MinimumWalkPlaybackSpeed { get; set; } = Defaults.MinimumWalkPlaybackSpeed;
        public float StrafeBackwardLegsAngle { get; set; } = Defaults.StrafeBackwardLegsAngle;
        public float StrafeForwardLegsAngle { get; set; } = Defaults.StrafeForwardLegsAngle;
        public float? StrafePhaseShift { get; set; }
        public List<IPivotCycleOffset> PivotCycleOffsetList { get; } = new();

        public IReadOnlyList<IPivotCycleOffset> PivotCycleOffsets => PivotCycleOffsetList;
    }
}
