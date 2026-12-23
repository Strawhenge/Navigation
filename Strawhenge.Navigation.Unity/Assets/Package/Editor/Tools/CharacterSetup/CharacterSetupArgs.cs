using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.CharacterSetup
{
    // What CharacterSetupGenerator sets up on a character. The settings assets are optional: left out, the scripts'
    // settings stay as they are (their defaults, with a warning, until set).
    sealed class CharacterSetupArgs
    {
        public const string DefaultChildName = "Navigation";

        // Children of that child, grouping Locomotion's and Destination's scripts.
        public const string LocomotionChildName = "Locomotion";
        public const string DestinationChildName = "Destination";

        // For Locomotion. Ignored if the root already has a motor.
        public CharacterSetupMotor Motor { get; set; }

        public bool Locomotion { get; set; } = true;

        public bool Destination { get; set; } = true;

        // A NavMeshObstacle beside the NavMeshAgent, so other agents avoid the character while it isn't on a trip.
        public bool Obstacle { get; set; } = true;

        public bool Facing { get; set; } = true;

        // MovementRestrictionsScript, which systems taking charge of the character's movement call (and, with
        // Locomotion, a LocomotionToggleScript reading it, even without Destination).
        public bool Restrictions { get; set; } = true;

        public bool Warp { get; set; } = true;

        // The character's Animator, on its root or below it. None for no animation: no movement sources, movement
        // source manager or MovementAnimationSyncScript.
        public Maybe<Animator> Animator { get; set; } = Maybe.None<Animator>();

        // A RootMotionRelayScript on the Animator's GameObject, so the Rigidbody motor turns during pivots. The
        // CharacterController motor gets one only when the Animator isn't on its GameObject, where it needs one.
        public bool RootMotionRelay { get; set; } = true;

        public Maybe<LocomotionSettingsScriptableObject> LocomotionSettings { get; set; } =
            Maybe.None<LocomotionSettingsScriptableObject>();

        public Maybe<DestinationSettingsScriptableObject> DestinationSettings { get; set; } =
            Maybe.None<DestinationSettingsScriptableObject>();

        public Maybe<NavMeshAgentModesScriptableObject> AgentModes { get; set; } =
            Maybe.None<NavMeshAgentModesScriptableObject>();

        // Set on every script with a logger field. Optional: without one, they log through a UnityLogger.
        public Maybe<LoggerScript> Logger { get; set; } = Maybe.None<LoggerScript>();

        // The child of the root the package's scripts go on (all but the motor, NavMeshAgent and NavMeshObstacle),
        // Locomotion's and Destination's on children of it.
        public string ChildName { get; set; } = DefaultChildName;
    }
}
