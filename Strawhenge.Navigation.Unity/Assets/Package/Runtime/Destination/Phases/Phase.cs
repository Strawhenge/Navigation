using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination.Phases
{
    // One stage of moving the agent. Phases know nothing about requests: they never make callbacks or
    // switch phase themselves. DestinationController enters them with the current args, if there are any, and
    // applies the PhaseStep they return. Phases that need the args keep them.
    abstract class Phase
    {
        // False while moving the character by hand (jumps and drops), or while it plays a pivot or landing:
        // those always finish, and a new request is followed once they're done.
        public virtual bool CanInterrupt => true;

        // Moving the character by hand along a jump or drop it has set off on, which finishes even when maneuvers are
        // disabled: there may be no ground under it. Everything else that can't be interrupted is abandoned then.
        public virtual bool IsCrossingLink => false;

        public virtual Vector3 Velocity => Vector3.zero;

        // In a phase that can't be interrupted, the facing it keeps, which may outlast its request (see Enter).
        // DestinationController reads the request's Strafe option for the others.
        public virtual bool KeptStrafe => false;

        // Entered for the current request. strafe is the facing to keep: the request's Strafe option, or, when the
        // previous phase couldn't be interrupted, the one that phase kept. Phases that don't need the request
        // override Enter(strafe) instead.
        public virtual void Enter(DestinationArgs.DestinationArgs args, bool strafe) => Enter(strafe);

        // Entered without a request: a phase that can't be interrupted handed over to this one (a jump's landing)
        // after its request was cancelled.
        public virtual void Enter(bool strafe)
        {
        }

        public abstract PhaseStep Update(float deltaTime);

        // Leaving for any reason: the next phase, an ended request or a redirect.
        public virtual void Exit()
        {
        }

        // Whether a new request can be applied without leaving this phase (see Redirect).
        public virtual bool CanRedirectInPlace() => false;

        // Can end the request, e.g. Finish(Inaccessible) when the new destination can't be reached.
        public virtual PhaseStep Redirect(DestinationArgs.DestinationArgs args) => PhaseStep.Continue;

        // The character's GameObject was reactivated. Unity resets a NavMeshAgent when its GameObject
        // is deactivated, so its path is gone: phases that rely on it must set it up again.
        public virtual PhaseStep OnAgentReactivated() => PhaseStep.Continue;

        // The Animator's replies to what a phase asked for. Ignored by phases that aren't waiting for them.
        public virtual PhaseStep OnJumpTriggered() => PhaseStep.Continue;

        public virtual PhaseStep OnPivotCompleted() => PhaseStep.Continue;

        public virtual PhaseStep OnLandingCompleted() => PhaseStep.Continue;
    }
}