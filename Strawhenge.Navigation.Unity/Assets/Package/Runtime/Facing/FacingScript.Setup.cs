using Strawhenge.Navigation.Unity.Destination;

namespace Strawhenge.Navigation.Unity
{
    // Test hooks. Call them before Awake (while the GameObject is inactive), or Awake finds the scripts itself.
    public sealed partial class FacingScript
    {
        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;
    }
}
