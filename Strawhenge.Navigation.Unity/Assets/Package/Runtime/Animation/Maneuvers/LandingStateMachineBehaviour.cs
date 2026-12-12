using Strawhenge.Common.Unity.AnimatorBehaviours;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.Maneuvers
{
    // Put on the landing sub-state machine. Tells the character's MovementAnimationSyncScript when the landing
    // animation starts and ends. It's found through the MovementAnimationRelayScript on the Animator's GameObject,
    // so it doesn't matter that Unity creates new instances of this behaviour when it rebuilds the Animator.
    public class LandingStateMachineBehaviour : StateMachineBehaviour
    {
        readonly AnimatorComponentCache<MovementAnimationRelayScript> _relay = new();

        // A state inside this state machine was entered: the landing animation has started.
        // OnStateEnter rather than OnStateMachineEnter, which is skipped by transitions straight to a state.
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (_relay.TryGetSync(animator, out var sync))
                sync.OnLandingStarted();
        }

        public override void OnStateMachineExit(Animator animator, int stateMachinePathHash)
        {
            if (_relay.TryGetSync(animator, out var sync))
                sync.OnLandingEnded();
        }
    }
}
