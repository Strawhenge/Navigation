using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity
{
    // Puts the character somewhere else straight away (loading a save, placing a character), through whatever is
    // moving it: Destination on a trip, Locomotion while it's on (normally only one of them is, through
    // LocomotionToggleScript; Destination goes first if both are). With neither, it moves the character's transform,
    // which is safe then: an inactive motor has turned off its CharacterController, or made its Rigidbody kinematic.
    //
    // Goes beside LocomotionScript and DestinationScript, on the character's root or a child of it. Either can be
    // missing (an object with Destination only, or neither).
    public sealed partial class WarpScript : MonoBehaviour
    {
        [Tooltip("The transform moved while neither Destination nor Locomotion is: the character's root. If not " +
                 "set, the motor's or NavMeshAgent's, found on this GameObject or its parents, else this one.")]
        [SerializeField] Transform _character;

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Found on this GameObject if not set. Optional.")]
        [SerializeField] DestinationScript _destination;

        // What the next warp would go through, for the inspector.
        internal bool WarpsThroughDestination => _destination != null && _destination.DestinationController.IsActive;

        internal bool WarpsThroughLocomotion => _locomotion != null && _locomotion.LocomotionController.IsActive;

        void Awake()
        {
            if (_locomotion == null)
                _locomotion = GetComponent<LocomotionScript>();

            if (_destination == null)
                _destination = GetComponent<DestinationScript>();
        }

        // Faces rotation when given, else keeps its facing.
        public void Warp(Vector3 position, Quaternion? rotation = null)
        {
            // Read before either warp: Destination's can stop a trip, and LocomotionToggleScript then turns
            // Locomotion on, which picks up the new position by itself.
            var throughDestination = WarpsThroughDestination;
            var throughLocomotion = WarpsThroughLocomotion;

            if (throughDestination)
                _destination.DestinationController.Warp(position, rotation);

            if (throughLocomotion)
                _locomotion.LocomotionController.Warp(position, rotation);

            if (throughDestination || throughLocomotion)
                return;

            if (_character == null)
                _character = FindCharacter();

            _character.SetPositionAndRotation(position, rotation ?? _character.rotation);
        }

        // What moves the character: the motor's or NavMeshAgent's GameObject. Without either (an object with
        // neither), this one, as before. Not warned about, as it's optional.
        Transform FindCharacter()
        {
            var motor = GetComponentInParent<CharacterMotorScript>();
            if (motor != null)
                return motor.transform;

            var navMeshAgent = GetComponentInParent<NavMeshAgent>();
            if (navMeshAgent != null)
                return navMeshAgent.transform;

            return transform;
        }
    }
}
