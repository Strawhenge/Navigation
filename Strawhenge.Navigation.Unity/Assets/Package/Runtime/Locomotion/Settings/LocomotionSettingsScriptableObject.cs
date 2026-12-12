using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Locomotion.Settings
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Locomotion Settings")]
    public class LocomotionSettingsScriptableObject : ScriptableObject, ILocomotionSettings
    {
        [Header("Speed")]
        [SerializeField] float _walkSpeed = DefaultLocomotionSettings.WalkSpeed;
        [SerializeField] float _runSpeed = DefaultLocomotionSettings.RunSpeed;
        [SerializeField] float _sprintSpeed = DefaultLocomotionSettings.SprintSpeed;

        [Tooltip("The walk and run speeds while strafing (m/s), in place of the ones above (strafing doesn't " +
                 "sprint), so strafe animations can move at their own speed. 0 to use the walk / run speed.")]
        [SerializeField] float _strafeWalkSpeed = DefaultLocomotionSettings.StrafeWalkSpeed;
        [SerializeField] float _strafeRunSpeed = DefaultLocomotionSettings.StrafeRunSpeed;

        [Tooltip("The slowest the character moves while there's move input (m/s), however little a stick is pushed, " +
                 "so it doesn't hold speeds its walk animation can't keep pace with. Never more than the selected " +
                 "speed. 0 for none.")]
        [SerializeField] float _minimumMoveSpeed = DefaultLocomotionSettings.MinimumMoveSpeed;

        [Header("Acceleration")]
        [SerializeField] float _acceleration = DefaultLocomotionSettings.Acceleration;
        [SerializeField] float _deceleration = DefaultLocomotionSettings.Deceleration;

        [Header("Turning")]
        [SerializeField] float _turnSpeed = DefaultLocomotionSettings.TurnSpeed;

        [Tooltip("From this turn angle (degrees) on, the speed is limited to the run speed straight away.")]
        [SerializeField] float _sharpTurnAngle = DefaultLocomotionSettings.SharpTurnAngle;

        [Tooltip("From this turn angle (degrees) on, the speed is limited to the walk speed straight away.")]
        [SerializeField] float _reversalAngle = DefaultLocomotionSettings.ReversalAngle;

        [Tooltip("Below this speed the character counts as standing, for stationary and start pivots.")]
        [SerializeField] float _stationaryPivotMaxSpeed = DefaultLocomotionSettings.StationaryPivotMaxSpeed;

        [Tooltip("How long the character holds still from standing, towards a direction a stationary or start " +
                 "pivot covers, to tell a tap (stationary pivot) from a hold (start pivot).")]
        [SerializeField] float _stationaryPivotDecisionTime = DefaultLocomotionSettings.StationaryPivotDecisionTime;

        [Tooltip("Turns on the spot from standing, played when the input is released quickly (a tap).")]
        [SerializeField] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _stationaryPivots;

        [Tooltip("Turns from standing that move off, played when the input is held. With no match, the " +
                 "character turns and moves off normally.")]
        [SerializeField] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _startPivots;

        [SerializeField] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _movingPivots;

        [Header("Jumping")]
        [SerializeField] float _jumpHeight = DefaultLocomotionSettings.JumpHeight;
        [SerializeField] float _coyoteTime = DefaultLocomotionSettings.CoyoteTime;

        [Tooltip("Jumps played while not strafing. The first that matches plays its wind-up animation, which " +
                 "launches the jump; with no match, the character jumps straight away.")]
        [SerializeField] SerializedSource<
            IJumpProfile,
            SerializedJumpProfile,
            JumpProfileScriptableObject>[] _jumps;

        [Tooltip("Jumps played while strafing, matched on speed and direction. With no match, the character " +
                 "jumps straight away.")]
        [SerializeField] SerializedSource<
            IStrafeJumpProfile,
            SerializedStrafeJumpProfile,
            StrafeJumpProfileScriptableObject>[] _strafeJumps;

        [SerializeField] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _jumpLandings;

        [Header("Gravity")]
        [SerializeField] float _gravity = DefaultLocomotionSettings.Gravity;

        [Tooltip("The downward speed a fall starts at when leaving the ground without jumping (walking off a ledge).")]
        [SerializeField] float _fallStartSpeed = DefaultLocomotionSettings.FallStartSpeed;

        [Header("Falling")]
        [SerializeField] float _fallDistance = DefaultLocomotionSettings.FallDistance;

        [SerializeField] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _fallLandings;

        [Header("Airborne")]
        [Tooltip("Whether the character can turn while jumping or falling. When off, it turns to the input once it lands.")]
        [SerializeField] bool _allowAirborneRotation = DefaultLocomotionSettings.AllowAirborneRotation;

        [Tooltip("Control over horizontal movement while jumping or falling. Controlled: as on the ground. " +
                 "Controlled Keeps Momentum: as on the ground, but carries on when the input is released. " +
                 "Momentum: none, carries on at the velocity it left the ground with.")]
        [SerializeField] AirborneMovement _airborneMovement = DefaultLocomotionSettings.AirborneMovement;

        [Header("Facing")]
        [Tooltip("With a facing target, standing still and not strafing: the character starts turning to face it " +
                 "once it's more than this far off its facing (degrees).")]
        [SerializeField] float _facingTurnStartAngle = DefaultLocomotionSettings.FacingTurnStartAngle;

        [Tooltip("Once turning to face the target, it keeps turning until it's within this (degrees). Less than the " +
                 "start angle, so it doesn't stop and start again as the target moves.")]
        [SerializeField] float _facingTurnStopAngle = DefaultLocomotionSettings.FacingTurnStopAngle;

        [Tooltip("How long (seconds) the target has to stay past the start angle before the turn begins. 0 to turn " +
                 "straight away.")]
        [SerializeField] float _facingTurnDelay = DefaultLocomotionSettings.FacingTurnDelay;

        float ILocomotionSettings.WalkSpeed => _walkSpeed;

        float ILocomotionSettings.RunSpeed => _runSpeed;

        float ILocomotionSettings.SprintSpeed => _sprintSpeed;

        float ILocomotionSettings.StrafeWalkSpeed => _strafeWalkSpeed;

        float ILocomotionSettings.StrafeRunSpeed => _strafeRunSpeed;

        float ILocomotionSettings.MinimumMoveSpeed => _minimumMoveSpeed;

        float ILocomotionSettings.Acceleration => _acceleration;

        float ILocomotionSettings.Deceleration => _deceleration;

        float ILocomotionSettings.TurnSpeed => _turnSpeed;

        float ILocomotionSettings.SharpTurnAngle => _sharpTurnAngle;

        float ILocomotionSettings.ReversalAngle => _reversalAngle;

        float ILocomotionSettings.StationaryPivotMaxSpeed => _stationaryPivotMaxSpeed;

        float ILocomotionSettings.StationaryPivotDecisionTime => _stationaryPivotDecisionTime;

        // The profile lists are resolved on every read; LocomotionScript reads them through CachedLocomotionSettings.
        IPivotProfile[] ILocomotionSettings.StationaryPivots =>
            ProfileSources.Resolve(_stationaryPivots);

        IPivotProfile[] ILocomotionSettings.StartPivots =>
            ProfileSources.Resolve(_startPivots);

        IPivotProfile[] ILocomotionSettings.MovingPivots =>
            ProfileSources.Resolve(_movingPivots);

        float ILocomotionSettings.JumpHeight => _jumpHeight;

        float ILocomotionSettings.CoyoteTime => _coyoteTime;

        IJumpProfile[] ILocomotionSettings.Jumps =>
            ProfileSources.Resolve(_jumps);

        IStrafeJumpProfile[] ILocomotionSettings.StrafeJumps =>
            ProfileSources.Resolve(_strafeJumps);

        ILandingProfile[] ILocomotionSettings.JumpLandings =>
            ProfileSources.Resolve(_jumpLandings);

        float ILocomotionSettings.Gravity => _gravity;

        float ILocomotionSettings.FallStartSpeed => _fallStartSpeed;

        float ILocomotionSettings.FallDistance => _fallDistance;

        ILandingProfile[] ILocomotionSettings.FallLandings =>
            ProfileSources.Resolve(_fallLandings);

        bool ILocomotionSettings.AllowAirborneRotation => _allowAirborneRotation;

        AirborneMovement ILocomotionSettings.AirborneMovement => _airborneMovement;

        float ILocomotionSettings.FacingTurnStartAngle => _facingTurnStartAngle;

        float ILocomotionSettings.FacingTurnStopAngle => _facingTurnStopAngle;

        float ILocomotionSettings.FacingTurnDelay => _facingTurnDelay;

        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}