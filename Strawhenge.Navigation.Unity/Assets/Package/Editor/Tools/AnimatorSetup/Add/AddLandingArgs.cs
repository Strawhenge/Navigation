using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // A landing for LandingStateGenerator.
    sealed class AddLandingArgs
    {
        public const float DefaultTransitionDuration = 0.25f;
        public const float DefaultExitTime = 0.8f;
        public const float DefaultStopDuration = 0.1f;

        public string Name { get; set; }

        public AnimationClip Clip { get; set; }

        public int Id { get; set; }

        public float Speed { get; set; } = 1f;

        // Into the landing, and out of it as its clip ends (seconds).
        public float TransitionDuration { get; set; } = DefaultTransitionDuration;

        // When the landing leaves as its clip ends (normalized).
        public float ExitTime { get; set; } = DefaultExitTime;

        // Out of the landing when 'Landing' is cleared (seconds).
        public float StopDuration { get; set; } = DefaultStopDuration;
    }
}
