using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.MovementSource.Locomotion
{
    // Test hooks. Call them before MovementSource is first read.
    public partial class LocomotionMovementSourceScript
    {
        ILogger _loggerOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;
    }
}
