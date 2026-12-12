using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.Gait
{
    // The Locomotion and Strafing blend trees blend on a gait, not a speed, so their thresholds are the same for every
    // character whatever its clips: Locomotion has idle at 0, the slowest walk at 0.5, walk at 1, run at 2 and sprint
    // at 3; Strafing has idle at the centre, walk at radius 1 and run at 2. A speed maps to a gait through the clips'
    // own speeds (IAnimationClipsSettings), linearly between them, so the clips the tree blends cover the ground at
    // the speed the character moves. Where no clip is fast or slow enough, the animation speed makes up the rest.
    // Nothing allocates.
    static class GaitMapping
    {
        internal const float Idle = 0f;
        internal const float SlowestWalk = 0.5f;
        internal const float Walk = 1f;
        internal const float Run = 2f;
        internal const float Sprint = 3f;

        // Below the slowest walk the tree blends the walk into idle; from there to walk speed it's the walk alone,
        // played slower (LocomotionAnimationSpeed). Held at Sprint above the sprint clip's speed.
        internal static float LocomotionGait(float speed, IAnimationClipsSettings clips)
        {
            var slowestWalkSpeed = clips.WalkSpeed * clips.MinimumWalkPlaybackSpeed;

            if (speed <= 0f)
                return Idle;

            if (speed < slowestWalkSpeed)
                return Between(speed, 0f, slowestWalkSpeed, Idle, SlowestWalk);

            if (speed < clips.WalkSpeed)
                return Between(speed, slowestWalkSpeed, clips.WalkSpeed, SlowestWalk, Walk);

            if (speed < clips.RunSpeed)
                return Between(speed, clips.WalkSpeed, clips.RunSpeed, Walk, Run);

            if (speed < clips.SprintSpeed)
                return Between(speed, clips.RunSpeed, clips.SprintSpeed, Run, Sprint);

            return Sprint;
        }

        // The Locomotion state's speed: below walk speed the walk plays slower, in proportion, down to the minimum
        // (slower than that it blends into idle); above the sprint clip's speed the sprint plays faster, so the feet
        // keep pace with the ground rather than sliding. Otherwise 1.
        internal static float LocomotionAnimationSpeed(float speed, IAnimationClipsSettings clips)
        {
            if (clips.WalkSpeed > 0f && speed < clips.WalkSpeed)
                return Mathf.Max(clips.MinimumWalkPlaybackSpeed, speed / clips.WalkSpeed);

            if (clips.SprintSpeed > 0f && speed > clips.SprintSpeed)
                return speed / clips.SprintSpeed;

            return 1f;
        }

        // The strafe gait's length, for a strafing speed. Held at Run above the strafe run clip's speed.
        internal static float StrafeGait(float speed, IAnimationClipsSettings clips)
        {
            if (speed <= 0f)
                return Idle;

            if (speed < clips.StrafeWalkSpeed)
                return Between(speed, 0f, clips.StrafeWalkSpeed, Idle, Walk);

            if (speed < clips.StrafeRunSpeed)
                return Between(speed, clips.StrafeWalkSpeed, clips.StrafeRunSpeed, Walk, Run);

            return Run;
        }

        // The Strafing state's speed: above the strafe run clip's speed the run plays faster. Otherwise 1.
        internal static float StrafeAnimationSpeed(float speed, IAnimationClipsSettings clips) =>
            clips.StrafeRunSpeed > 0f && speed > clips.StrafeRunSpeed
                ? speed / clips.StrafeRunSpeed
                : 1f;

        // speed is in [fromSpeed, toSpeed), so toSpeed > fromSpeed.
        static float Between(float speed, float fromSpeed, float toSpeed, float fromGait, float toGait) =>
            Mathf.Lerp(fromGait, toGait, (speed - fromSpeed) / (toSpeed - fromSpeed));
    }
}
