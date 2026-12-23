using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedSource;
using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.PriorityManager;
using Strawhenge.Navigation.Unity.Destination.Settings;
using UnityEngine;
using UnityEngine.AI;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Destination
{
    public sealed partial class DestinationScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string NavMeshAgentFieldName = nameof(_navMeshAgent);
        internal const string NavMeshObstacleFieldName = nameof(_navMeshObstacle);
        internal const string ModesFieldName = nameof(_modes);
        internal const string SettingsFieldName = nameof(_settings);
        internal const string LoggerFieldName = nameof(_logger);

        [SerializeField] NavMeshAgent _navMeshAgent;
        [SerializeField] NavMeshAgentModesScriptableObject _modes;

        // Optional: on whenever the agent is off (idle, paused, Locomotion driving), so other agents' avoidance still
        // sees the character. Leave Carve off: a hole under the character breaks its next trip's start.
        [SerializeField] NavMeshObstacle _navMeshObstacle;

        // Optional: without one, the controller logs through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        [SerializeField] SerializedSource<
            IDestinationSettings,
            SerializedDestinationSettings,
            DestinationSettingsScriptableObject> _settings;

        DestinationController _destinationController;

        public DestinationController DestinationController => _destinationController ??= Create();

        void Awake()
        {
            _destinationController ??= Create();
        }

        // Disabling this component, or deactivating its GameObject, mid-trip pauses the trip: the agent is
        // disabled and its avoidance priority slot freed. Enabling it again takes a slot back, sets the
        // agent up again and carries on with the trip.
        void OnEnable()
        {
            DestinationController.Resume();
        }

        void OnDisable()
        {
            DestinationController.Suspend();
        }

        void Update()
        {
            DestinationController.Update(Time.deltaTime);
        }

        // Read live rather than copied, so edits to the settings apply straight away.
        IDestinationSettings ResolveSettings(ILogger logger)
        {
            if (_settingsOverride != null)
                return _settingsOverride;

            if (_settings != null && _settings.TryGetValue(out var settings))
                return settings;

            logger.LogWarning($"'{nameof(_settings)}' not set - using defaults.");
            return DefaultDestinationSettings.Instance;
        }

        DestinationController Create()
        {
            var logger = _loggerOverride ?? (_logger != null
                ? _logger.Logger
                : new UnityLogger(gameObject));

            // Found in the parents too, so this can go on a child of the character's root, where the agent is.
            ComponentRefHelper.EnsureHierarchyOrParentComponent(ref _navMeshAgent, nameof(_navMeshAgent), this, logger);

            INavMeshAgentModes modes = _modesOverride;
            if (modes == null && _modes != null)
                modes = _modes;

            if (modes == null)
            {
                logger.LogWarning($"Missing '{nameof(_modes)}'.");
                modes = new FixedNavMeshAgentModes(_navMeshAgent.areaMask);
            }

            var agent = new Agent(
                _navMeshAgent,
                modes,
                SingleAgentPriorityManager.Instance,
                logger,
                _navMeshObstacle);

            return new DestinationController(agent, logger, ResolveSettings(logger));
        }
    }
}