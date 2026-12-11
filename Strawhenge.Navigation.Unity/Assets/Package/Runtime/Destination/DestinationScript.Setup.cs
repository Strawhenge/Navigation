using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.Settings;
using UnityEngine.AI;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Destination
{
    // Test hooks. Call them before Awake (while the GameObject is inactive): the controller is built
    // once, so later calls have no effect.
    public sealed partial class DestinationScript
    {
        INavMeshAgentModes _modesOverride;
        IDestinationSettings _settingsOverride;
        ILogger _loggerOverride;

        internal void SetNavMeshAgent(NavMeshAgent navMeshAgent) => _navMeshAgent = navMeshAgent;

        internal void SetNavMeshObstacle(NavMeshObstacle navMeshObstacle) => _navMeshObstacle = navMeshObstacle;

        internal void SetModes(INavMeshAgentModes modes) => _modesOverride = modes;

        internal void SetSettings(IDestinationSettings settings) => _settingsOverride = settings;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;
    }
}
