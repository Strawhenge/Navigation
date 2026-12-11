using Strawhenge.Navigation.Unity.Destination;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.MovementSource.Destination
{
    // Test hooks. Call them before MovementSource is first read.
    public partial class DestinationMovementSourceScript
    {
        ILogger _loggerOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        internal void SetDestination(DestinationScript destination) => _destination = destination;
    }
}
