using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.PriorityManager;
using UnityEngine;
using UnityEngine.AI;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Destination
{
    class Agent
    {
        // Reused to avoid garbage; it is never assigned to the agent. Not thread safe.
        static readonly NavMeshPath AccessibilityPath = new();

        // Unity supports 32 NavMesh areas.
        const int AreaCount = 32;

        // Unity's built-in Jump area, which the links generated with the NavMesh (jumps across and drops) are in.
        const int JumpArea = 2;

        readonly INavMeshAgentModes _agentModes;
        readonly AgentPriorityManager _priorityManager;
        readonly NavMeshObstacle _obstacle;
        readonly ILogger _logger;
        bool _hasPriority;
        bool _isSuspended;

        // The obstacle (optional) stands in for the agent while it's disabled, so other agents' avoidance still
        // sees the character: it's on whenever the agent is off, and off whenever the agent is on.
        public Agent(
            NavMeshAgent agent,
            INavMeshAgentModes agentModes,
            AgentPriorityManager priorityManager,
            ILogger logger,
            NavMeshObstacle obstacle = null)
        {
            _agentModes = agentModes;
            _priorityManager = priorityManager;
            _obstacle = obstacle;
            _logger = logger;

            NavMeshAgent = agent;

            SetObstacleEnabled(!agent.enabled);
        }

        public NavMeshAgent NavMeshAgent { get; }

        // The mode last applied by Enable.
        public bool IsLeisurely { get; private set; }

        // Set by DestinationController. While true, every mode's area mask leaves out the Jump area, so paths don't
        // use jumps or drops, and phases don't start pivots or landings.
        public bool ManeuversDisabled { get; set; }

        public void Enable(bool leisurely)
        {
            SetAgentEnabled(true);

            ReservePriority(leisurely);

            ApplyMode(leisurely);
            IsLeisurely = leisurely;
        }

        // Applies the mode in use again, after ManeuversDisabled changed. The agent must be enabled.
        public void RefreshMode() => ApplyMode(IsLeisurely);

        public void Disable()
        {
            SetAgentEnabled(false);
            _isSuspended = false;

            if (!_hasPriority)
                return;

            _priorityManager.ReleasePriority(NavMeshAgent);
            _hasPriority = false;
        }

        // DestinationScript was disabled mid-trip, on its own or with its GameObject: pause by disabling
        // the agent, which stops it, and free the avoidance priority slot. Resume undoes both. Unity drops
        // a disabled agent's path, so the current phase sets the agent up again (Phase.OnAgentReactivated).
        // Nothing to do while idle, when the agent is already disabled.
        public void Suspend()
        {
            if (!NavMeshAgent.enabled)
                return;

            SetAgentEnabled(false);
            _isSuspended = true;

            if (!_hasPriority)
                return;

            _priorityManager.ReleasePriority(NavMeshAgent);
            _hasPriority = false;
        }

        // Re-enabled: enable the agent again and reserve a slot for the mode in use, unless something
        // already has. Away from the NavMesh it stays off (Unity warns when it can't place an agent): the
        // trip reaches Preparing, which ends it as Inaccessible, and stopping the trip disables it for good.
        public void Resume()
        {
            if (!_isSuspended || !IsNearNavMesh(IsLeisurely))
                return;

            _isSuspended = false;
            SetAgentEnabled(true);

            // Area costs aren't saved with the agent, so they're applied again rather than trusted to
            // survive the disable.
            ApplyMode(IsLeisurely);

            if (!_hasPriority)
                ReservePriority(IsLeisurely);
        }

        // The only place the agent is turned on or off. Unity warns when an agent and an obstacle are both active
        // on one GameObject, so the one turning off goes first.
        void SetAgentEnabled(bool enabled)
        {
            if (enabled)
            {
                SetObstacleEnabled(false);
                NavMeshAgent.enabled = true;
            }
            else
            {
                NavMeshAgent.enabled = false;
                SetObstacleEnabled(true);
            }
        }

        void SetObstacleEnabled(bool enabled)
        {
            if (_obstacle != null)
                _obstacle.enabled = enabled;
        }

        void ReservePriority(bool leisurely)
        {
            // Release first so re-enabling (or switching mode) never holds two slots.
            if (_hasPriority)
                _priorityManager.ReleasePriority(NavMeshAgent);

            if (leisurely)
                _priorityManager.ReserveLowPriority(NavMeshAgent);
            else
                _priorityManager.ReserveHighPriority(NavMeshAgent);

            _hasPriority = true;
            _isSuspended = false;
        }

        // The single place a mode is chosen.
        INavMeshAgentMode GetMode(bool leisurely) =>
            leisurely ? _agentModes.Leisurely : _agentModes.Default;

        public int GetAreaMask(bool leisurely)
        {
            var areaMask = GetMode(leisurely).AreaMask;

            return ManeuversDisabled
                ? areaMask & ~(1 << JumpArea)
                : areaMask;
        }

        // Sets every area, not only the ones the mode overrides: the agent keeps the costs it's given, so
        // an area made costly by the previous mode would otherwise stay costly. Costs only take on the
        // NavMesh (Unity logs an error for each one otherwise): an agent enabled off it (a trip restarted
        // somewhere unwalkable) gets them from Warp once it's placed, or the trip ends as Inaccessible.
        void ApplyMode(bool leisurely)
        {
            NavMeshAgent.areaMask = GetAreaMask(leisurely);

            if (!NavMeshAgent.isOnNavMesh)
                return;

            var mode = GetMode(leisurely);

            for (var area = 0; area < AreaCount; area++)
                NavMeshAgent.SetAreaCost(area, GetAreaCost(mode, area));
        }

        static float GetAreaCost(INavMeshAgentMode mode, int area) =>
            mode.TryGetAreaCost(area, out var cost) ? cost : NavMesh.GetAreaCost(area);

        // Asks the NavMesh directly, so the agent is never enabled or moved and nothing is logged.
        // Only a complete path counts as accessible, and only to the exact location: this never falls
        // back to the nearest NavMesh point, as an approximate request does.
        public bool IsLocationAccessible(Vector3 location, bool leisurely)
        {
            var filter = CreatePathQueryFilter(leisurely);

            // Start from the nearest NavMesh point within one agent height of the character.
            if (!NavMesh.SamplePosition(GetCurrentPosition(), out var start, NavMeshAgent.height, filter))
                return false;

            return NavMesh.CalculatePath(start.position, location, filter, AccessibilityPath) &&
                   AccessibilityPath.status == NavMeshPathStatus.PathComplete;
        }

        // Whether there's NavMesh within one agent height of the character, for the mode's area mask. The
        // agent is only ever enabled where there is: Unity warns when it can't place one. A query only, like
        // IsLocationAccessible.
        public bool IsNearNavMesh(bool leisurely) =>
            NavMesh.SamplePosition(
                GetCurrentPosition(),
                out _,
                NavMeshAgent.height,
                CreateQueryFilter(leisurely));

        // The nearest point on the NavMesh to location, within maxDistance, using the mode's area mask.
        // A query only, like IsLocationAccessible: the agent is never enabled, moved or reconfigured.
        public bool TryGetNearestNavMeshPoint(Vector3 location, bool leisurely, float maxDistance, out Vector3 point)
        {
            if (NavMesh.SamplePosition(location, out var hit, maxDistance, CreateQueryFilter(leisurely)))
            {
                point = hit.position;
                return true;
            }

            point = location;
            return false;
        }

        NavMeshQueryFilter CreateQueryFilter(bool leisurely) => new()
        {
            agentTypeID = NavMeshAgent.agentTypeID,
            areaMask = GetAreaMask(leisurely)
        };

        // With the mode's area costs too. They don't change whether a path is complete, but the query then
        // searches the way the agent would.
        NavMeshQueryFilter CreatePathQueryFilter(bool leisurely)
        {
            var mode = GetMode(leisurely);
            var filter = CreateQueryFilter(leisurely);

            for (var area = 0; area < AreaCount; area++)
                filter.SetAreaCost(area, GetAreaCost(mode, area));

            return filter;
        }

        // Warping puts the agent back on the NavMesh with the project's area costs (the mask is kept, as
        // it's saved on the component), so the mode's costs are applied again. Warp the agent through
        // here, never NavMeshAgent.Warp directly.
        public void Warp(Vector3 position)
        {
            if (!NavMeshAgent.Warp(position))
                _logger.LogWarning(
                    $"NavMeshAgent '{NavMeshAgent.name}' couldn't be warped to {position} - it may be too far " +
                    "from the NavMesh.");

            ApplyMode(IsLeisurely);
        }

        public Vector3 GetCurrentPosition() =>
            NavMeshAgent.transform.position;

        public void SetCurrentPosition(Vector3 position) =>
            NavMeshAgent.transform.position = position;
    }
}