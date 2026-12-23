using Strawhenge.Navigation.Unity.Destination.Phases;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Destination
{
    // Owns the current request and makes every callback. Phases only move the agent: they're entered with the
    // current args, if there are any, and each update return what should happen next (PhaseStep).
    public class DestinationController
    {
        readonly Agent _agent;
        readonly Preparing _preparing;
        readonly Moving _moving;
        readonly Jumping _jumping;
        readonly Falling _falling;
        readonly Landing _landing;
        readonly Pivoting _pivoting;
        readonly Paused _paused;

        // The request being carried out. Null when there is none, including while a jump or drop
        // finishes after its request was cancelled.
        DestinationArgs.DestinationArgs _current;

        // What the agent is doing. Null when idle. Can outlive _current: a phase that can't be interrupted
        // (a jump, drop, pivot or landing) always finishes.
        Phase _phase;

        // The request changed, or the agent was reactivated, during a phase that can't be interrupted (a
        // jump, drop, pivot or landing). The agent's path is then stale, so it goes through Preparing rather
        // than Moving once that phase, and any that follows it without a break (a jump's landing), is done.
        bool _restartWhenSettled;

        // How many DestinationPause handles are held. While any is, a trip is paused (see Pause).
        int _pauseCount;

        internal DestinationController(
            Agent agent,
            ILogger logger,
            IDestinationSettings settings)
        {
            _agent = agent;

            settings = new CachedDestinationSettings(settings, logger);

            var targets = new TargetResolver(agent, settings);

            _pivoting = new Pivoting(agent, settings, logger);
            _preparing = new Preparing(agent, targets, _pivoting);
            _moving = new Moving(agent, targets, _pivoting);
            _landing = new Landing(agent, settings, logger);
            _jumping = new Jumping(agent, settings, _landing, logger);
            _falling = new Falling(agent, settings, _landing);
            _paused = new Paused(agent);

            _jumping.JumpTriggerRequested += OnJumpTriggerRequested;
            _jumping.JumpTriggerCancelled += OnJumpTriggerCancelled;
            _jumping.JumpBegan += OnJumpBegan;
            _jumping.JumpEnded += OnJumpEnded;
            _falling.FallBegan += OnFallBegan;
            _falling.FallEnded += OnFallEnded;
            _landing.LandingRequested += OnLandingRequested;
            _landing.LandingCancelled += OnLandingCancelled;
            _pivoting.PivotRequested += OnPivotRequested;
            _pivoting.PivotCancelled += OnPivotCancelled;
        }

        public event Action Activated;
        public event Action Deactivated;

        // IsPaused changed.
        public event Action PausedChanged;
        // A jump reached its off-mesh link and a jump profile matched: it waits there for the profile's wind-up
        // animation, until TriggerJump is called (the OnJumpLaunch animation event does this), or the
        // AnimatorWaitTimeout passes.
        internal event Action<FootVariantId> JumpTriggerRequested;
        public event Action JumpBegan;
        public event Action JumpEnded;
        public event Action FallBegan;
        public event Action FallEnded;

        // A pivot profile matched the turn towards the path, before setting off or on the way: the agent
        // waits until CompletePivot is called (MovementAnimationSyncScript does this), or the settings'
        // AnimatorWaitTimeout passes. Never while strafing.
        internal event Action<FootVariantId> PivotRequested;

        // A jump or drop landed and a landing profile matched: the agent waits until CompleteLanding is
        // called (MovementAnimationSyncScript does this), or the settings' AnimatorWaitTimeout passes.
        internal event Action<int> LandingRequested;

        // A requested pivot, landing or deferred jump trigger is no longer wanted, and won't be completed:
        // the character couldn't navigate, or a pivot or landing timed out. Whatever plays them (e.g.
        // MovementAnimationSyncScript) should drop them.
        internal event Action PivotCancelled;
        internal event Action LandingCancelled;
        internal event Action JumpTriggerCancelled;

        // A point to face (FacingScript sets it on both controllers), read every update. A strafe trip turns to
        // face it while moving, at the agent's angular speed; jumps, drops, pivots and landings keep their facing,
        // and a trip that isn't strafing follows its path. FacingTarget.None for none.
        internal FacingTarget FacingTarget { get; set; } = FacingTarget.None;

        // Stays true until a jump or drop in progress lands, even if its request has already ended.
        public bool IsActive => _phase != null;

        // A trip is held paused (see Pause). It's still active: it carries on once nothing pauses it.
        public bool IsPaused => _phase == _paused;

        // How many pauses are held, for the inspector (a pause that's never released keeps a trip paused).
        internal int PauseCount => _pauseCount;

        public Vector3 CurrentVelocity => _phase?.Velocity ?? Vector3.zero;

        // The current request's Strafe option (a jump or drop keeps the one it started with). Not
        // NavMeshAgent.updateRotation, which jumps and drops also turn off while they move the character.
        // A phase that can be interrupted always has a request.
        public bool IsStrafing => _phase != null && (_phase.CanInterrupt ? _current.Strafe : _phase.KeptStrafe);

        // True if there is a complete path from the agent's current position, using the area mask of
        // the given mode. Has no side effects on the agent. Only the exact location counts: unlike an
        // approximate GoTo, this never falls back to the nearest point on the NavMesh.
        public bool IsLocationAccessible(Vector3 location, bool leisurely = false) =>
            _agent.IsLocationAccessible(location, leisurely);

        // The previous request, if any, is called back straight away, even mid-jump or drop. The new
        // request is followed once the jump or drop lands.
        public void GoTo(DestinationArgs.DestinationArgs args)
        {
            var previous = _current;
            var wasIdle = _phase == null;
            var redirectedPhase = _phase;
            var redirectInPlace = !wasIdle && _phase.CanInterrupt && _phase.CanRedirectInPlace();

            _current = args;

            if (wasIdle)
            {
                // A pause held before the trip: it starts once nothing pauses it.
                Enter(_pauseCount > 0 ? PhaseId.Paused : PhaseId.Preparing);
                Activated?.Invoke();
            }
            else if (!_phase.CanInterrupt)
            {
                _restartWhenSettled = true;
            }
            // While paused it stays paused: the new request is carried out once nothing pauses it.
            else if (!redirectInPlace && _phase != _paused)
            {
                Enter(PhaseId.Preparing);
            }

            // Called back last, so a callback that calls GoTo or Cancel finds everything up to date.
            previous?.Callback(DestinationResult.CancelledByNewDestination);

            // Steer only if the callback didn't start a newer request or cancel: setting the destination
            // twice in one call chain leaves the agent heading for the first of the two.
            if (redirectInPlace && ReferenceEquals(_current, args) && _phase == redirectedPhase)
                Apply(redirectedPhase.Redirect(args));
        }

        // The request is called back straight away. Mid-jump or drop, the character still lands first,
        // and stays active until then.
        public void Cancel()
        {
            if (_current == null)
                return;

            if (_phase.CanInterrupt)
            {
                Finish(DestinationResult.Cancelled);
                return;
            }

            var cancelled = _current;
            _current = null;

            cancelled.Callback(DestinationResult.Cancelled);
        }

        // Puts the character somewhere else straight away (loading a save, placing a character), by moving the
        // transform. While idle that's all: with Locomotion on, warp through LocomotionController instead (or
        // WarpScript, which picks), as its motor keeps the character where it was. On a trip, whatever the agent was
        // doing stops as it does for a pause (even mid-jump, drop, pivot or landing, still pairing JumpBegan/JumpEnded
        // and FallBegan/FallEnded and raising the cancels), and the trip starts again from the new position through
        // Preparing, or stays paused while a pause is held. It isn't a pause itself: IsPaused doesn't change. A jump,
        // drop, pivot or landing finishing after its request was cancelled just stops. Faces rotation when given.
        internal void Warp(Vector3 position, Quaternion? rotation = null)
        {
            // First, so anything a stop sets off (Deactivated turning Locomotion on) finds the character there. The
            // agent is disabled next, before it can put the transform back.
            var transform = _agent.NavMeshAgent.transform;
            transform.SetPositionAndRotation(position, rotation ?? transform.rotation);

            if (_phase != null)
                RestartTrip();
        }

        // Leaves whatever the agent is doing, even a phase that can't be interrupted, and starts the trip again through
        // Preparing from where the character is. One whose request was already cancelled just stops, and a paused one
        // stays paused.
        void RestartTrip()
        {
            if (_current == null)
            {
                _agent.Disable();
                Stop();
                return;
            }

            _restartWhenSettled = false;

            if (_phase == _paused)
                return;

            _agent.Disable();
            Enter(_pauseCount > 0 ? PhaseId.Paused : PhaseId.Preparing);
        }

        internal bool AreManeuversDisabled => _agent.ManeuversDisabled;

        // While disabled (MovementRestrictions.DisableManeuvers) trips don't pivot or play landings, and their paths
        // leave out the Jump area, so jumps and drops aren't used: a trip goes another way, or, with none, ends as a
        // trip that can't reach its destination does. Applies to a trip under way: its path is calculated again, and
        // a pivot, landing or jump still waiting for its wind-up is abandoned (PivotCancelled / LandingCancelled /
        // JumpTriggerCancelled). A jump or drop already under way finishes first. IsLocationAccessible follows it too.
        internal void SetManeuversDisabled(bool disabled)
        {
            if (_agent.ManeuversDisabled == disabled)
                return;

            _agent.ManeuversDisabled = disabled;

            // Idle: the next trip follows it.
            if (_phase == null)
                return;

            if (_phase == _moving)
            {
                if (!disabled)
                    _pivoting.SuppressUntilTurned();

                Apply(_moving.Replan());
                return;
            }

            // Preparing (which Paused resumes through too) calculates the path anyway.
            if (_phase.CanInterrupt)
                return;

            if (_phase.IsCrossingLink)
                _restartWhenSettled = true;
            else
                RestartTrip();
        }

        // Holds the trip paused until the handle is released, and any other pauses too: the agent is disabled
        // straight away, before this returns, so nothing else moving the character (a ragdoll, an action's root
        // motion) has to share a frame with it. Even mid-jump, drop, pivot or landing: whatever moves the character
        // instead won't play a pivot or landing for it. Leaving the phase still pairs JumpBegan/JumpEnded and
        // FallBegan/FallEnded, and raises PivotCancelled / LandingCancelled / JumpTriggerCancelled. The trip is kept
        // (IsActive stays true) and restarts through Preparing, from wherever the character is, once the last pause
        // is released; off the NavMesh it ends as Inaccessible. A pause held while idle makes the next trip start
        // paused. A jump, drop, pivot or landing finishing after its request was cancelled just stops.
        //
        // Release every handle taken, including when the holder is disabled or destroyed: one that's never
        // released keeps trips paused for good (the DestinationScript inspector shows how many are held).
        public DestinationPause Pause()
        {
            var pause = new DestinationPause(this);
            _pauseCount++;

            if (_pauseCount == 1)
                PauseTrip();

            return pause;
        }

        internal void Release()
        {
            _pauseCount--;

            if (_pauseCount == 0 && _phase == _paused)
                Enter(PhaseId.Preparing);
        }

        // Idle, the agent is already off: every way a trip ends disables it, and an agent left enabled in a
        // prefab is turned off by Resume when DestinationScript is first enabled.
        internal void Update(float deltaTime)
        {
            if (_phase == null)
                return;

            Apply(_phase.Update(deltaTime));
            TurnTowardsFacingTarget(deltaTime);
        }

        // The agent doesn't turn the character on a strafe trip (updateRotation is off), so this does.
        void TurnTowardsFacingTarget(float deltaTime)
        {
            if (_phase != _moving || _current == null || !_current.Strafe)
                return;

            var transform = _agent.NavMeshAgent.transform;

            if (!FacingTarget.TryGetDirection(transform.position, out var direction))
                return;

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(direction),
                _agent.NavMeshAgent.angularSpeed * deltaTime);
        }

        // The Animator's replies, passed on by DestinationMovementSource. Ignored unless the current phase
        // is waiting for them.
        internal void TriggerJump()
        {
            if (_phase != null)
                Apply(_phase.OnJumpTriggered());
        }

        internal void CompletePivot()
        {
            if (_phase != null)
                Apply(_phase.OnPivotCompleted());
        }

        internal void CompleteLanding()
        {
            if (_phase != null)
                Apply(_phase.OnLandingCompleted());
        }

        // While the GameObject is inactive: frees the avoidance priority slot, keeping the trip.
        internal void Suspend() => _agent.Suspend();

        internal void Resume()
        {
            // Cancelled while paused: nothing to resume, so make sure the agent stays disabled.
            if (_phase == null)
            {
                _agent.Disable();
                return;
            }

            _agent.Resume();

            // Unity dropped the agent's path while it was disabled. A jump or drop is moved by hand, so it
            // carries on, and the path is set up again once it lands.
            if (_phase.CanInterrupt)
                Apply(_phase.OnAgentReactivated());
            else
                _restartWhenSettled = true;
        }

        // The first pause taken (see Pause).
        void PauseTrip()
        {
            if (_phase == null)
                return;

            // A jump, drop, pivot or landing whose request was cancelled: it has already been called back, so
            // there's nothing to carry on with.
            if (_current == null)
            {
                _agent.Disable();
                Stop();
                return;
            }

            _restartWhenSettled = false;
            Enter(PhaseId.Paused);
        }

        void Apply(PhaseStep step)
        {
            if (step.Result.HasSome(out var result))
            {
                Finish(result);
                return;
            }

            if (step.IsContinue)
                return;

            var next = step.Next;

            if (!_phase.CanInterrupt)
            {
                // Handing over to another phase that can't be interrupted (a jump's landing): it plays even
                // if the request was cancelled, and a restart waits until it's done too.
                if (!GetPhase(next).CanInterrupt)
                {
                    Enter(next);
                    return;
                }

                // Done after its request was cancelled; the callback has already been made.
                if (_current == null)
                {
                    Stop();
                    return;
                }

                if (_restartWhenSettled && next == PhaseId.Moving)
                    next = PhaseId.Preparing;

                _restartWhenSettled = false;
            }

            Enter(next);
        }

        void Enter(PhaseId id)
        {
            var next = GetPhase(id);

            // A run of phases that can't be interrupted keeps the facing the first one started with, even if
            // the request changed or was cancelled meanwhile.
            var strafe = _phase != null && !_phase.CanInterrupt && !next.CanInterrupt
                ? _phase.KeptStrafe
                : _current.Strafe;

            var wasPaused = IsPaused;

            _phase?.Exit();
            _phase = next;

            if (_current != null)
                _phase.Enter(_current, strafe);
            else
                _phase.Enter(strafe);

            if (wasPaused != IsPaused)
                PausedChanged?.Invoke();
        }

        // Every change is made before the callback, so a callback that calls GoTo or Cancel starts afresh.
        void Finish(DestinationResult result)
        {
            var finished = _current;
            _current = null;

            Stop();

            finished.Callback(result);
        }

        void Stop()
        {
            var wasPaused = IsPaused;

            _phase.Exit();
            _phase = null;
            _restartWhenSettled = false;

            // Off as soon as the trip ends, before anything hears of it, not on the next Update: a pause taken
            // straight after (a ragdoll, when cancelling was a reaction to it) has no trip to pause, and the agent
            // would otherwise keep moving the character until then.
            _agent.Disable();

            if (wasPaused)
                PausedChanged?.Invoke();

            Deactivated?.Invoke();
        }

        Phase GetPhase(PhaseId id) => id switch
        {
            PhaseId.Preparing => _preparing,
            PhaseId.Moving => _moving,
            PhaseId.Jumping => _jumping,
            PhaseId.Falling => _falling,
            PhaseId.Landing => _landing,
            PhaseId.Pivoting => _pivoting,
            PhaseId.Paused => _paused,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };

        void OnJumpTriggerRequested(FootVariantId jumpId) => JumpTriggerRequested?.Invoke(jumpId);

        void OnJumpBegan() => JumpBegan?.Invoke();

        void OnJumpEnded() => JumpEnded?.Invoke();

        void OnFallBegan() => FallBegan?.Invoke();

        void OnFallEnded() => FallEnded?.Invoke();

        void OnLandingRequested(int landingId) => LandingRequested?.Invoke(landingId);

        void OnPivotRequested(FootVariantId pivotId) => PivotRequested?.Invoke(pivotId);

        void OnPivotCancelled() => PivotCancelled?.Invoke();

        void OnLandingCancelled() => LandingCancelled?.Invoke();

        void OnJumpTriggerCancelled() => JumpTriggerCancelled?.Invoke();
    }
}