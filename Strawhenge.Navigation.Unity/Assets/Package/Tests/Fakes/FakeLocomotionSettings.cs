using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    sealed class FakeLocomotionSettings : ILocomotionSettings
    {
        public float WalkSpeed { get; set; } = DefaultLocomotionSettings.WalkSpeed;
        public float RunSpeed { get; set; } = DefaultLocomotionSettings.RunSpeed;
        public float SprintSpeed { get; set; } = DefaultLocomotionSettings.SprintSpeed;
        public float StrafeWalkSpeed { get; set; } = DefaultLocomotionSettings.StrafeWalkSpeed;
        public float StrafeRunSpeed { get; set; } = DefaultLocomotionSettings.StrafeRunSpeed;
        public float MinimumMoveSpeed { get; set; } = DefaultLocomotionSettings.MinimumMoveSpeed;
        public float Acceleration { get; set; } = DefaultLocomotionSettings.Acceleration;
        public float Deceleration { get; set; } = DefaultLocomotionSettings.Deceleration;
        public float TurnSpeed { get; set; } = DefaultLocomotionSettings.TurnSpeed;
        public float SharpTurnAngle { get; set; } = DefaultLocomotionSettings.SharpTurnAngle;
        public float ReversalAngle { get; set; } = DefaultLocomotionSettings.ReversalAngle;
        public float StationaryPivotMaxSpeed { get; set; } = DefaultLocomotionSettings.StationaryPivotMaxSpeed;
        public float StationaryPivotDecisionTime { get; set; } = DefaultLocomotionSettings.StationaryPivotDecisionTime;
        public IPivotProfile[] StationaryPivots { get; set; } = Array.Empty<IPivotProfile>();
        public IPivotProfile[] StartPivots { get; set; } = Array.Empty<IPivotProfile>();
        public IPivotProfile[] MovingPivots { get; set; } = Array.Empty<IPivotProfile>();
        public float JumpHeight { get; set; } = DefaultLocomotionSettings.JumpHeight;
        public float CoyoteTime { get; set; } = DefaultLocomotionSettings.CoyoteTime;
        public IJumpProfile[] Jumps { get; set; } = Array.Empty<IJumpProfile>();
        public IStrafeJumpProfile[] StrafeJumps { get; set; } = Array.Empty<IStrafeJumpProfile>();
        public ILandingProfile[] JumpLandings { get; set; } = Array.Empty<ILandingProfile>();
        public float Gravity { get; set; } = DefaultLocomotionSettings.Gravity;
        public float FallStartSpeed { get; set; } = DefaultLocomotionSettings.FallStartSpeed;
        public float FallDistance { get; set; } = DefaultLocomotionSettings.FallDistance;
        public ILandingProfile[] FallLandings { get; set; } = Array.Empty<ILandingProfile>();
        public bool AllowAirborneRotation { get; set; } = DefaultLocomotionSettings.AllowAirborneRotation;
        public AirborneMovement AirborneMovement { get; set; } = DefaultLocomotionSettings.AirborneMovement;
        public float FacingTurnStartAngle { get; set; } = DefaultLocomotionSettings.FacingTurnStartAngle;
        public float FacingTurnStopAngle { get; set; } = DefaultLocomotionSettings.FacingTurnStopAngle;
        public float FacingTurnDelay { get; set; } = DefaultLocomotionSettings.FacingTurnDelay;
    }
}
