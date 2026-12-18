using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity.Destination.Phases
{
    // The agent follows its path at the request's speed, whether that's a walk, jog or run, handing
    // over to Jumping or Falling at off-mesh links, and to Pivoting when a moving pivot matches a turn. For a moving
    // target, it calculates the path again as the target moves.
    class Moving : Phase
    {
        const float MinArrivalDistance = 0.1f;

        // For a moving target, the path is calculated again once the target has moved far enough from where it was:
        // at least MinTargetMovement (metres), or this fraction of the distance to it when that's further, as small
        // movements hardly change the path to something far away. Not more often than MinRepathInterval (seconds),
        // except for a target that has come within arrival distance, so the agent doesn't run on past it.
        const float MinTargetMovement = 0.25f;
        const float TargetMovementPerDistance = 0.1f;
        const float MinRepathInterval = 0.25f;

        readonly Agent _agent;
        readonly TargetResolver _targets;
        readonly Pivoting _pivoting;
        readonly NavMeshPath _recalculatedPath = new();

        // The request it was entered for, or redirected to.
        DestinationArgs.DestinationArgs _args;

        // Since the phase was entered, or the path was last calculated here.
        float _timeSincePath;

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
            _timeSincePath = 0f;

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
            _timeSincePath = 0f;

            // Paused (DestinationScript disabled): the agent is disabled and can't be steered.
            // OnAgentReactivated starts this request through Preparing when it's enabled again.
            if (IsAgentUnavailable())
                return PhaseStep.Continue;

            if (!_targets.TryResolve(args, out var target, out var failure))
                return PhaseStep.Finish(failure);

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
        internal PhaseStep Replan()
        {
            if (IsAgentUnavailable())
                return PhaseStep.Continue;

            _agent.RefreshMode();

            // On a link, the agent may not be over the NavMesh to calculate from. Update deals with the link.
            if (_agent.NavMeshAgent.isOnOffMeshLink)
                return Redirect(_args);

            return _targets.TryResolve(_args, out var target, out var failure)
                ? CalculatePathTo(target)
                : PhaseStep.Finish(failure);
        }

        // Keeps the agent moving. Calculated straight away, as Preparing does, rather than with SetDestination: when
        // there's no way there, the agent can briefly report a complete path with no distance remaining, which would
        // end the trip as Arrived (and warp an exact request to its destination).
        PhaseStep CalculatePathTo(Vector3 target)
        {
            _timeSincePath = 0f;
            _agent.NavMeshAgent.CalculatePath(target, _recalculatedPath);

            return IsAccessible(_recalculatedPath.status, _args) && _agent.NavMeshAgent.SetPath(_recalculatedPath)
                ? PhaseStep.Continue
                : PhaseStep.Finish(DestinationResult.Inaccessible);
        }

        // Same request: Preparing re-enables the agent, warps it to where it is, reserves its slot and
        // calculates the path again.
        public override PhaseStep OnAgentReactivated() => PhaseStep.To(PhaseId.Preparing);

        public override PhaseStep Update(float deltaTime)
        {
            var args = _args;
            _timeSincePath += deltaTime;

            // Disabled or off the NavMesh by something else: start again from where the character is (Preparing
            // ends the trip as Inaccessible off the NavMesh).
            if (IsAgentUnavailable())
                return PhaseStep.To(PhaseId.Preparing);

            if (!args.Target.TryGetLocation(out var location))
                return PhaseStep.Finish(DestinationResult.TargetLost);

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

            var isAtPathEnd = IsAtPathEnd(args);
            var isNearTarget = IsNearTarget(args, location);

            if (isAtPathEnd && isNearTarget)
            {
                if (args.LocationMustBeExact)
                    _agent.Warp(location);

                return PhaseStep.Finish(DestinationResult.Arrived);
            }

            if (args.Target.IsMoving && ShouldRepath(location, isAtPathEnd, isNearTarget))
            {
                var step = Repath(args, isAtPathEnd);

                if (!step.IsContinue)
                    return step;
            }

            return !args.Strafe && TryPivot()
                ? PhaseStep.To(PhaseId.Pivoting)
                : PhaseStep.Continue;
        }

        bool ShouldRepath(Vector3 location, bool isAtPathEnd, bool isNearTarget)
        {
            var movement = Vector3.Distance(_targets.ResolvedLocation, location);

            // It came to the agent. Only a new path tells whether it has arrived: there may be a wall between them.
            if (isNearTarget && movement >= MinTargetMovement)
                return true;

            if (_timeSincePath < MinRepathInterval)
                return false;

            // The target moved away, however little, since the path was calculated, or the trip would have ended.
            if (isAtPathEnd)
                return true;

            var distance = Vector3.Distance(_agent.GetCurrentPosition(), location);
            return movement >= Mathf.Max(MinTargetMovement, distance * TargetMovementPerDistance);
        }

        // A target that has left the NavMesh (climbed onto something, say) may come back, so the agent carries on to
        // where it last could be reached, and the trip ends there if it hasn't.
        PhaseStep Repath(DestinationArgs.DestinationArgs args, bool isAtPathEnd)
        {
            if (_targets.TryResolve(args, out var target, out var failure))
                return CalculatePathTo(target);

            _timeSincePath = 0f;

            return isAtPathEnd || args.MustHaveCompletePath
                ? PhaseStep.Finish(failure)
                : PhaseStep.Continue;
        }

        bool IsOnJumpOrDrop() =>
            _agent.NavMeshAgent.currentOffMeshLinkData.linkType is
                OffMeshLinkType.LinkTypeJumpAcross or
                OffMeshLinkType.LinkTypeDropDown;

        // With a stopping distance of 0, remainingDistance can stay just above 0, so arrival allows at
        // least MinArrivalDistance. Applied here rather than to the agent, so its settings are left alone.
        bool IsAtPathEnd(DestinationArgs.DestinationArgs args) =>
            !_agent.NavMeshAgent.pathPending &&
            _agent.NavMeshAgent.remainingDistance <= GetArrivalDistance(args);

        float GetArrivalDistance(DestinationArgs.DestinationArgs args) =>
            args.TargetDistance ?? Mathf.Max(_agent.NavMeshAgent.stoppingDistance, MinArrivalDistance);

        // Whether the agent is near enough, in a straight line, to where the path would end now. A moving target has
        // usually moved a little since the path was calculated, so its movement is added to the end of the path, rather
        // than calculating it again on every update near the end. The end of the path, not the target itself, as the
        // path to a target that can't be reached ends short of it. Measured flat apart from the target's movement:
        // one that has gone up to another floor isn't near.
        bool IsNearTarget(DestinationArgs.DestinationArgs args, Vector3 location)
        {
            if (!args.Target.IsMoving || location == _targets.ResolvedLocation)
                return true;

            var offset = _agent.NavMeshAgent.pathEndPosition - _agent.GetCurrentPosition();
            offset.y = 0f;
            offset += location - _targets.ResolvedLocation;

            return offset.magnitude <= GetArrivalDistance(args);
        }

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
            (!args.MustHaveCompletePath && status == NavMeshPathStatus.PathPartial);
    }
}