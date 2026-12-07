using Strawhenge.Navigation.Unity.Destination;

namespace Strawhenge.Navigation.Unity
{
    // Test hooks. Call them before Awake (while the GameObject is inactive).
    public sealed partial class LocomotionToggleScript
    {
        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;
    }
}
