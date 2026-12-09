using Strawhenge.Navigation.Unity.Destination;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity
{
    // Test hooks. Call them before Awake (while the GameObject is inactive).
    public sealed partial class LocomotionToggleScript
    {
        ILogger _loggerOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;

        internal void SetRestrictions(MovementRestrictionsScript restrictions) => _restrictions = restrictions;
    }
}
