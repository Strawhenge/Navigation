using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Locomotion
{
    // Test hooks. Call them before Awake (while the GameObject is inactive); Awake keeps what was set.
    public sealed partial class LocomotionScript
    {
        ILocomotionSettings _settingsOverride;
        ILogger _loggerOverride;

        internal void SetMotor(CharacterMotorScript motor) => _motor = motor;

        internal void SetSettings(ILocomotionSettings settings)
        {
            _settingsOverride = settings;
            _controller?.SetSettings(new CachedLocomotionSettings(settings, _controllerLogger));
        }

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;
    }
}
