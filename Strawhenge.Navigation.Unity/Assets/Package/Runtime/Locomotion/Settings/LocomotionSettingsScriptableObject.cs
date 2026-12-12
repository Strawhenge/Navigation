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