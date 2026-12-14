using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    // What a character's animation clips are like, for MovementAnimationSyncScript. Characters share one base
    // Animator controller, with an AnimatorOverrideController per set of clips; the controller's own values (blend
    // trees, behaviours) are shared by every override, so anything that depends on the clips is set here instead.
    public interface IAnimationClipsSettings
    {
        // How fast each clip moves the character when it plays at its normal rate (m/s).
        float WalkSpeed { get; }

        float RunSpeed { get; }

        float SprintSpeed { get; }

        float StrafeWalkSpeed { get; }

        float StrafeRunSpeed { get; }

        // The slowest the walk clip plays, as a fraction of normal (0.1 to 1). Slower than WalkSpeed times this, the
        // controller blends the walk into idle instead.
        float MinimumWalkPlaybackSpeed { get; }

        // For strafe clips that turn the legs round going backwards (the Strafing tree split into forward-legs and
        // backward-legs trees on 'Strafe Legs'): past this angle from forward (degrees, 0 to 180, left and right
        // alike), strafing changes to the backward legs.
        float StrafeBackwardLegsAngle { get; }

        // Below this angle from forward (degrees, no more than StrafeBackwardLegsAngle), strafing changes back to the
        // forward legs. Between the two it keeps the legs it has, so the two sets don't blend for long.
        float StrafeForwardLegsAngle { get; }

        // Where a foot lands in the strafe clips minus where it lands in the locomotion clips (-1 to 1), in place of
        // the CycleSyncStateMachineBehaviours' own phase shift. Null to use theirs.
        float? StrafePhaseShift { get; }

        // In place of the LocomotionCycleOffsetStateMachineBehaviour's own cycle offset, for the pivot playing.
        IReadOnlyList<IPivotCycleOffset> PivotCycleOffsets { get; }
    }
}
