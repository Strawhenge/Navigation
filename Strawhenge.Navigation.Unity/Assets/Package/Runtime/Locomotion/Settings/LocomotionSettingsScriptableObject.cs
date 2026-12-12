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
        // The same settings as inline ones, drawn as if they were this asset's own fields.
        [SerializeField, Flatten] SerializedLocomotionSettings _settings = new();

        // The settings' fields before they moved into _settings, kept only for Strawhenge → Common → Migrate To
        // Nested Field to copy from. To be removed once every asset is migrated.
#pragma warning disable CS0169 // Read only by the migration tool, through serialization.
        [SerializeField, HideInInspector] float _walkSpeed;
        [SerializeField, HideInInspector] float _runSpeed;
        [SerializeField, HideInInspector] float _sprintSpeed;
        [SerializeField, HideInInspector] float _strafeWalkSpeed;
        [SerializeField, HideInInspector] float _strafeRunSpeed;
        [SerializeField, HideInInspector] float _minimumMoveSpeed;
        [SerializeField, HideInInspector] float _acceleration;
        [SerializeField, HideInInspector] float _deceleration;
        [SerializeField, HideInInspector] float _turnSpeed;
        [SerializeField, HideInInspector] float _sharpTurnAngle;
        [SerializeField, HideInInspector] float _reversalAngle;
        [SerializeField, HideInInspector] float _stationaryPivotMaxSpeed;
        [SerializeField, HideInInspector] float _stationaryPivotDecisionTime;
        [SerializeField, HideInInspector] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _stationaryPivots;
        [SerializeField, HideInInspector] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _startPivots;
        [SerializeField, HideInInspector] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _movingPivots;
        [SerializeField, HideInInspector] float _jumpHeight;
        [SerializeField, HideInInspector] float _coyoteTime;
        [SerializeField, HideInInspector] SerializedSource<
            IJumpProfile,
            SerializedJumpProfile,
            JumpProfileScriptableObject>[] _jumps;
        [SerializeField, HideInInspector] SerializedSource<
            IStrafeJumpProfile,
            SerializedStrafeJumpProfile,
            StrafeJumpProfileScriptableObject>[] _strafeJumps;
        [SerializeField, HideInInspector] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _jumpLandings;
        [SerializeField, HideInInspector] float _gravity;
        [SerializeField, HideInInspector] float _fallStartSpeed;
        [SerializeField, HideInInspector] float _fallDistance;
        [SerializeField, HideInInspector] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _fallLandings;
        [SerializeField, HideInInspector] bool _allowAirborneRotation;
        [SerializeField, HideInInspector] AirborneMovement _airborneMovement;
        [SerializeField, HideInInspector] float _facingTurnStartAngle;
        [SerializeField, HideInInspector] float _facingTurnStopAngle;
        [SerializeField, HideInInspector] float _facingTurnDelay;
#pragma warning restore CS0169

        ILocomotionSettings Settings => _settings;

        // The profile lists are resolved on every read; LocomotionScript reads them through CachedLocomotionSettings.
        float ILocomotionSettings.WalkSpeed => Settings.WalkSpeed;

        float ILocomotionSettings.RunSpeed => Settings.RunSpeed;

        float ILocomotionSettings.SprintSpeed => Settings.SprintSpeed;

        float ILocomotionSettings.StrafeWalkSpeed => Settings.StrafeWalkSpeed;

        float ILocomotionSettings.StrafeRunSpeed => Settings.StrafeRunSpeed;

        float ILocomotionSettings.MinimumMoveSpeed => Settings.MinimumMoveSpeed;

        float ILocomotionSettings.Acceleration => Settings.Acceleration;

        float ILocomotionSettings.Deceleration => Settings.Deceleration;

        float ILocomotionSettings.TurnSpeed => Settings.TurnSpeed;

        float ILocomotionSettings.SharpTurnAngle => Settings.SharpTurnAngle;

        float ILocomotionSettings.ReversalAngle => Settings.ReversalAngle;

        float ILocomotionSettings.StationaryPivotMaxSpeed => Settings.StationaryPivotMaxSpeed;

        float ILocomotionSettings.StationaryPivotDecisionTime => Settings.StationaryPivotDecisionTime;

        IPivotProfile[] ILocomotionSettings.StationaryPivots => Settings.StationaryPivots;

        IPivotProfile[] ILocomotionSettings.StartPivots => Settings.StartPivots;

        IPivotProfile[] ILocomotionSettings.MovingPivots => Settings.MovingPivots;

        float ILocomotionSettings.JumpHeight => Settings.JumpHeight;

        float ILocomotionSettings.CoyoteTime => Settings.CoyoteTime;

        IJumpProfile[] ILocomotionSettings.Jumps => Settings.Jumps;

        IStrafeJumpProfile[] ILocomotionSettings.StrafeJumps => Settings.StrafeJumps;

        ILandingProfile[] ILocomotionSettings.JumpLandings => Settings.JumpLandings;

        float ILocomotionSettings.Gravity => Settings.Gravity;

        float ILocomotionSettings.FallStartSpeed => Settings.FallStartSpeed;

        float ILocomotionSettings.FallDistance => Settings.FallDistance;

        ILandingProfile[] ILocomotionSettings.FallLandings => Settings.FallLandings;

        bool ILocomotionSettings.AllowAirborneRotation => Settings.AllowAirborneRotation;

        AirborneMovement ILocomotionSettings.AirborneMovement => Settings.AirborneMovement;

        float ILocomotionSettings.FacingTurnStartAngle => Settings.FacingTurnStartAngle;

        float ILocomotionSettings.FacingTurnStopAngle => Settings.FacingTurnStopAngle;

        float ILocomotionSettings.FacingTurnDelay => Settings.FacingTurnDelay;

        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}