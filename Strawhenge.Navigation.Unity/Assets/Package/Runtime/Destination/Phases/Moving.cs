using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity.Destination.Phases
{
    // The agent follows its path at the request's speed, whether that's a walk, jog or run, handing
    // over to Jumping or Falling at off-mesh links, and to Pivoting when a moving pivot matches a turn.
    class Moving : Phase
    {
        const float MinArrivalDistance = 0.1f;

        readonly Agent _agent;
        readonly TargetResolver _targets;
        readonly Pivoting _pivoting;
        readonly NavMeshPath _replannedPath = new();

        // The request it was entered for, or redirected to.
        DestinationArgs.DestinationArgs _args;

        public Moving(Agent agent, TargetResolver targets, Pivoting pivoting)
        {
            _agent = agent;
            _targets = targets;
            _pivoting = pivoting;
        }

        public override Vector3 Velocity =>
            IsAgentUnavailable()
                ? Vector3.zero
                : _agent.NavMeshAgent.velocity;

        // Every redirect is applied in place, so the agent keeps moving.
        public override bool CanRedirectInPlace() => true;

        public override void Enter(DestinationArgs.DestinationArgs args, bool strafe)
        {
            _args = args;

            if (!IsAgentUnavailable())
                _agent.NavMeshAgent.isStopped = false;
        }

        public override void Exit()
        {
            if (!IsAgentUnavailable())
                _agent.NavMeshAgent.isStopped = true;
        }

        public override PhaseStep Redirect(DestinationArgs.DestinationArgs args)
        {
            _args = args;

            // Paused (DestinationScript disabled): the agent is disabled and can't be steered.
            // OnAgentReactivated starts this request through Preparing when it's enabled again.
            if (IsAgentUnavailable())
                return PhaseStep.Continue;

            if (!_targets.TryResolve(args, out var target))
                return PhaseStep.Finish(DestinationResult.Inaccessible);

            // Re-reserves avoidance priority and applies the mode's area mask. Before the destination,
            // so the new path is calculated with the new mask. Compared with the mode actually applied,
            // since in a chain of redirects the previous request may never have been applied.
            if (args.Leisurely != _agent.IsLeisurely)
                _agent.Enable(args.Leisurely);

            _agent.NavMeshAgent.updateRotation = !args.Strafe;
            _agent.NavMeshAgent.speed = args.Speed;

            // False if no path can be requested, e.g. for an exact destination off the NavMesh. Unity then
            // keeps the old path, which would take the agent to the previous destination.
            return _agent.NavMeshAgent.SetDestination(target)
                ? PhaseStep.Continue
                : PhaseStep.Finish(DestinationResult.Inaccessible);
        }

        // Maneuvers were disabled or enabled, which changes the areas paths can use: calculates the path again, keeping
        // the agent moving. While the agent is disabled, OnAgentReactivated does it.
        // Calculated straight away, as Preparing does, rather than with SetDestination: when the new areas leave no way
        // there, the agent can briefly report a complete path with no distance remaining, which would end the trip as
        // Arrived (and warp an exact request to its destination).
        internal PhaseStep Replan()
        {
            if (IsAgentUnavailable())
                return PhaseStep.Continue;

            _agent.RefreshMode();

            // On a link, the agent may not be over the NavMesh to calculate from. Update deals with the link.
            if (_agent.NavMeshAgent.isOnOffMeshLink)
                return Redirect(_args);

            if (!_targets.TryResolve(_args, out var target))
                return PhaseStep.Finish(DestinationResult.Inaccessible);

            _agent.NavMeshAgent.CalculatePath(target, _replannedPath);

            return IsAccessible(_replannedPath.status, _args) && _agent.NavMeshAgent.SetPath(_replannedPath)
                ? PhaseStep.Continue
                : PhaseStep.Finish(DestinationResult.Inaccessible);
        }

        // Same request: Preparing re-enables the agent, warps it to where it is, reserves its slot and
        // calculates the path again.
        public override PhaseStep OnAgentReactivated() => PhaseStep.To(PhaseId.Preparing);

        public override PhaseStep Update(float deltaTime)
        {
            var args = _args;

            // Disabled or off the NavMesh by something else: start again from where the character is (Preparing
            // ends the trip as Inaccessible off the NavMesh).
            if (IsAgentUnavailable())
                return PhaseStep.To(PhaseId.Preparing);

            if (!IsPathAccessible(args))
                return PhaseStep.Finish(DestinationResult.Inaccessible);

            if (_agent.NavMeshAgent.isOnOffMeshLink)
            {
                // Reached a jump or drop before the path without it was ready. Disabled, the agent lets go of the
                // link, and Preparing starts again from where the character is.
                if (_agent.ManeuversDisabled && IsOnJumpOrDrop())
                {
                    _agent.Disable();
                    return PhaseStep.To(PhaseId.Preparing);
                }

                switch (_agent.NavMeshAgent.currentOffMeshLinkData.linkType)
                {
                    case OffMeshLinkType.LinkTypeJumpAcross:
                        return PhaseStep.To(PhaseId.Jumping);
                    case OffMeshLinkType.LinkTypeDropDown:
                        return PhaseStep.To(PhaseId.Falling);
                    case OffMeshLinkType.LinkTypeManual:
                    default:
                        _agent.NavMeshAgent.CompleteOffMeshLink();
                        break;
                }
            }

            if (!IsAtDestination(args))
                return !args.Strafe && TryPivot()
                    ? PhaseStep.To(PhaseId.Pivoting)
                    : PhaseStep.Continue;

            if (args.LocationMustBeExact)
                _agent.Warp(args.Location);

            return PhaseStep.Finish(DestinationResult.Arrived);
        }

        bool IsOnJumpOrDrop() =>
            _agent.NavMeshAgent.currentOffMeshLinkData.linkType is
                OffMeshLinkType.LinkTypeJumpAcross or
                OffMeshLinkType.LinkTypeDropDown;

        // With a stopping distance of 0, remainingDistance can stay just above 0, so arrival allows at
        // least MinArrivalDistance. Applied here rather than to the agent, so its settings are left alone.
        bool IsAtDestination(DestinationArgs.DestinationArgs args) =>
            !_agent.NavMeshAgent.pathPending &&
            _agent.NavMeshAgent.remainingDistance <=
            (args.TargetDistance ?? Mathf.Max(_agent.NavMeshAgent.stoppingDistance, MinArrivalDistance));

        // The turn is from the character's facing to the way the agent wants to go (desiredVelocity), which
        // swings round at a corner while the agent's own rotation catches up.
        bool TryPivot()
        {
            var desiredVelocity = _agent.NavMeshAgent.desiredVelocity;
            desiredVelocity.y = 0f;

            if (desiredVelocity.sqrMagnitude < 0.0001f)
                return false;

            var velocity = _agent.NavMeshAgent.velocity;
            velocity.y = 0f;

            var turnAngle = Vector3.SignedAngle(
                _agent.NavMeshAgent.transform.forward,
                desiredVelocity,
                Vector3.up);

            return _pivoting.TrySetUpMoving(velocity.magnitude, turnAngle);
        }

        bool IsAgentUnavailable() =>
            !_agent.NavMeshAgent.isActiveAndEnabled ||
            !_agent.NavMeshAgent.isOnNavMesh;

        // pathStatus, not path.status: the path getter allocates a new NavMeshPath on every read.
        bool IsPathAccessible(DestinationArgs.DestinationArgs args) =>
            IsAccessible(_agent.NavMeshAgent.pathStatus, args);

        static bool IsAccessible(NavMeshPathStatus status, DestinationArgs.DestinationArgs args) =>
            status == NavMeshPathStatus.PathComplete ||
            (!args.LocationMustBeExact && status == NavMeshPathStatus.PathPartial);
    }
}