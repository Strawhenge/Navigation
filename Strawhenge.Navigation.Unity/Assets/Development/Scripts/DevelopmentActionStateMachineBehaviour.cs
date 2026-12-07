using Strawhenge.Common.Unity.AnimatorBehaviours;
using UnityEngine;

namespace Development
{
    // On each held action's state: tells DevelopmentActionScript (on the Animator's GameObject) the action has ended
    // as the state exits, so it gives back the hold, the pause and root motion.
    public class DevelopmentActionStateMachineBehaviour : StateMachineBehaviour
    {
        readonly AnimatorComponentCache<DevelopmentActionScript> _actions = new();

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (_actions.TryGet(animator, out var actions))
                actions.OnHeldActionStateExited();
        }
    }
}
