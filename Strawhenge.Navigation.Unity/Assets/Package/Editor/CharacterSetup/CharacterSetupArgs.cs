using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // What CharacterSetupGenerator sets up on a character. The settings assets are optional: left out, the scripts'
    // settings stay as they are (their defaults, with a warning, until set).
    sealed class CharacterSetupArgs
    {
        public const string DefaultChildName = "Navigation";

        // For Locomotion. Ignored if the root already has a motor.
        public CharacterSetupMotor Motor { get; set; }

        public bool Locomotion { get; set; } = true;

        public bool Destination { get; set; } = true;

        // A NavMeshObstacle beside the NavMeshAgent, so other agents avoid the character while it isn't on a trip.
        public bool Obstacle { get; set; } = true;

        public bool Facing { get; set; } = true;

        public bool Warp { get; set; } = true;

        // The character's Animator, on its root or below it. Null for no animation: no movement sources, movement
        // source manager or MovementAnimationSyncScript.
        public Animator Animator { get; set; }

        // A RootMotionRelayScript on the Animator's GameObject, so the Rigidbody motor turns during pivots. The
        // CharacterController motor gets one only when the Animator isn't on its GameObject, where it needs one.
        public bool RootMotionRelay { get; set; } = true;

        public LocomotionSettingsScriptableObject LocomotionSettings { get; set; }

        public DestinationSettingsScriptableObject DestinationSettings { get; set; }

        public NavMeshAgentModesScriptableObject AgentModes { get; set; }

        public AnimationClipsSettingsScriptableObject ClipsSettings { get; set; }

        // The child of the root the package's scripts go on (all but the motor, NavMeshAgent and NavMeshObstacle).
        public string ChildName { get; set; } = DefaultChildName;
    }
}
