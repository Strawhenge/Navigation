using Strawhenge.Navigation.Unity.Locomotion.Settings;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    // One per Animator controller (the base one, and each AnimatorOverrideController): the settings for its clips,
    // which the scene's AnimationClipsSettingsResolverScript gives the characters using it.
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Animation Clips Settings")]
    public class AnimationClipsSettingsScriptableObject : ScriptableObject, IAnimationClipsSettings
    {
        [Header("Clip Speeds")]
        [Tooltip("How fast the walk clip moves the character at its normal rate (m/s). Below this speed it plays " +
                 "slower, so the feet keep pace with the ground rather than sliding. 0 turns that off.")]
        [SerializeField] float _walkSpeed = DefaultAnimationClipsSettings.WalkSpeed;

        [Tooltip("How fast the run clip moves the character at its normal rate (m/s).")]
        [SerializeField] float _runSpeed = DefaultAnimationClipsSettings.RunSpeed;

        [Tooltip("How fast the sprint clip moves the character at its normal rate (m/s).")]
        [SerializeField] float _sprintSpeed = DefaultAnimationClipsSettings.SprintSpeed;

        [Tooltip("How fast the strafe walk clips move the character at their normal rate (m/s).")]
        [SerializeField] float _strafeWalkSpeed = DefaultAnimationClipsSettings.StrafeWalkSpeed;

        [Tooltip("How fast the strafe run clips move the character at their normal rate (m/s).")]
        [SerializeField] float _strafeRunSpeed = DefaultAnimationClipsSettings.StrafeRunSpeed;

        [Tooltip("The slowest the walk clip plays, as a fraction of normal. Slower than Walk Speed times this, the " +
                 "controller blends the walk into idle instead.")]
        [SerializeField, Range(0.1f, 1f)] float _minimumWalkPlaybackSpeed =
            DefaultAnimationClipsSettings.MinimumWalkPlaybackSpeed;

        [Header("Strafe Legs")]
        [Tooltip("For strafe clips that turn the legs round going backwards (the Strafing tree split into " +
                 "forward-legs and backward-legs trees): past this angle from forward (degrees, left and right " +
                 "alike), strafing changes to the backward legs. Between the last forward-legs direction and the " +
                 "first backward-legs one.")]
        [SerializeField, Range(0f, 180f)] float _strafeBackwardLegsAngle =
            DefaultAnimationClipsSettings.StrafeBackwardLegsAngle;

        [Tooltip("Below this angle from forward (degrees), strafing changes back to the forward legs. Keep it below " +
                 "Strafe Backward Legs Angle: between the two the legs stay as they are, so they don't flick between " +
                 "the sets.")]
        [SerializeField, Range(0f, 180f)] float _strafeForwardLegsAngle =
            DefaultAnimationClipsSettings.StrafeForwardLegsAngle;

        [Header("Cycle Timing")]
        [Tooltip("Use the strafe phase shift below in place of the CycleSyncStateMachineBehaviours' own.")]
        [SerializeField] bool _overrideStrafePhaseShift;

        [Tooltip("Where a foot lands in the strafe clips minus where the same foot lands in the locomotion clips.")]
        [SerializeField, Range(-1f, 1f)] float _strafePhaseShift;

        [Tooltip("In place of the LocomotionCycleOffsetStateMachineBehaviour's own cycle offset, for the pivot " +
                 "playing.")]
        [SerializeField] SerializedPivotCycleOffset[] _pivotCycleOffsets;

        public float WalkSpeed => _walkSpeed;

        public float RunSpeed => _runSpeed;

        public float SprintSpeed => _sprintSpeed;

        public float StrafeWalkSpeed => _strafeWalkSpeed;

        public float StrafeRunSpeed => _strafeRunSpeed;

        public float MinimumWalkPlaybackSpeed => _minimumWalkPlaybackSpeed;

        public float StrafeBackwardLegsAngle => _strafeBackwardLegsAngle;

        public float StrafeForwardLegsAngle => _strafeForwardLegsAngle;

        public float? StrafePhaseShift => _overrideStrafePhaseShift ? _strafePhaseShift : null;

        public IReadOnlyList<IPivotCycleOffset> PivotCycleOffsets =>
            _pivotCycleOffsets ?? Array.Empty<SerializedPivotCycleOffset>();

        // Changing the pivot entries rebuilds the cached lookup on its next read.
        void OnValidate() => ProfileCacheVersion.Invalidate();
    }
}
