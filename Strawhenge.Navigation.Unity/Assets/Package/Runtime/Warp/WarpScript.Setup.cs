using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Warp
{
    // Test hooks. Call them before Awake (while the GameObject is inactive), or Awake finds the scripts itself.
    public sealed partial class WarpScript
    {
        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;

        internal void SetCharacter(Transform character) => _character = character;
    }
}
