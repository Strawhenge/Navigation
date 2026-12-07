using Strawhenge.Navigation.Unity.Destination;

namespace Strawhenge.Navigation.Unity
{
    // Test hooks. Call them before MovementSource is first read.
    public partial class DestinationMovementSourceScript
    {
        internal void SetDestination(DestinationScript destination) => _destination = destination;
    }
}
