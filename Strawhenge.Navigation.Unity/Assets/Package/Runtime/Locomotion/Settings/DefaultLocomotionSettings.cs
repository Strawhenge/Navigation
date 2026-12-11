using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System;

namespace Strawhenge.Navigation.Unity.Locomotion.Settings
{
    sealed class DefaultLocomotionSettings : ILocomotionSettings
    {
        internal const float WalkSpeed = 1.5f;
        internal const float RunSpeed = 5;
        internal const float SprintSpeed = 8;
        internal const float StrafeWalkSpeed = 0;
        internal const float StrafeRunSpeed = 0;
        internal const float MinimumMoveSpeed = 0;
        internal const float Acceleration = 10;
        internal const float Deceleration = 30;
        internal const float TurnSpeed = 360;
        internal const float SharpTurnAngle = 40;
        internal const float ReversalAngle = 120;
        internal const float StationaryPivotMaxSpeed = 1;
        internal const float StationaryPivotDecisionTime = 0.15f;
        internal const float JumpHeight = 1;
        internal const float CoyoteTime = 0.2f;
        internal const float Gravity = -9.81f;
        internal const float FallStartSpeed = 2;
        internal const float FallDistance = 1;
        internal const bool AllowAirborneRotation = true;
        internal const AirborneMovement AirborneMovement = Settings.AirborneMovement.Controlled;
        internal const float FacingTurnStartAngle = 30;
        internal const float FacingTurnStopAngle = 5;
        internal const float FacingTurnDelay = 0;

        public static ILocomotionSettings Instance { get; } = new DefaultLocomotionSettings();

        DefaultLocomotionSettings()
        {
        }

        float ILocomotionSettings.WalkSpeed => WalkSpeed;

        float ILocomotionSettings.RunSpeed => RunSpeed;

        float ILocomotionSettings.SprintSpeed => SprintSpeed;

        float ILocomotionSettings.StrafeWalkSpeed => StrafeWalkSpeed;

        float ILocomotionSettings.StrafeRunSpeed => StrafeRunSpeed;

        float ILocomotionSettings.MinimumMoveSpeed => MinimumMoveSpeed;

        float ILocomotionSettings.Acceleration => Acceleration;

        float ILocomotionSettings.Deceleration => Deceleration;

        float ILocomotionSettings.TurnSpeed => TurnSpeed;

        float ILocomotionSettings.SharpTurnAngle => SharpTurnAngle;

        float ILocomotionSettings.ReversalAngle => ReversalAngle;

        float ILocomotionSettings.StationaryPivotMaxSpeed => StationaryPivotMaxSpeed;

        IPivotProfile[] ILocomotionSettings.StationaryPivots => Array.Empty<IPivotProfile>();

        IPivotProfile[] ILocomotionSettings.StartPivots => Array.Empty<IPivotProfile>();

        float ILocomotionSettings.StationaryPivotDecisionTime => StationaryPivotDecisionTime;

        IPivotProfile[] ILocomotionSettings.MovingPivots => Array.Empty<IPivotProfile>();

        float ILocomotionSettings.JumpHeight => JumpHeight;

        float ILocomotionSettings.CoyoteTime => CoyoteTime;

        IJumpProfile[] ILocomotionSettings.Jumps => Array.Empty<IJumpProfile>();

        IStrafeJumpProfile[] ILocomotionSettings.StrafeJumps => Array.Empty<IStrafeJumpProfile>();

        ILandingProfile[] ILocomotionSettings.JumpLandings => Array.Empty<ILandingProfile>();

        float ILocomotionSettings.Gravity => Gravity;

        float ILocomotionSettings.FallStartSpeed => FallStartSpeed;

        float ILocomotionSettings.FallDistance => FallDistance;

        ILandingProfile[] ILocomotionSettings.FallLandings => Array.Empty<ILandingProfile>();

        bool ILocomotionSettings.AllowAirborneRotation => AllowAirborneRotation;

        AirborneMovement ILocomotionSettings.AirborneMovement => AirborneMovement;

        float ILocomotionSettings.FacingTurnStartAngle => FacingTurnStartAngle;

        float ILocomotionSettings.FacingTurnStopAngle => FacingTurnStopAngle;

        float ILocomotionSettings.FacingTurnDelay => FacingTurnDelay;
    }
}