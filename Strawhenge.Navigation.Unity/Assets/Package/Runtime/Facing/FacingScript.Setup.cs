using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Facing
{
    // Test hooks. Call SetLocomotion and SetDestination before Awake (while the GameObject is inactive), or Awake
    // finds the scripts itself. SetLogger can be called at any time.
    public sealed partial class FacingScript
    {
        ILogger _loggerOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;
    }
}
