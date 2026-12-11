using Strawhenge.Common.Unity.AnimatorBehaviours;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.Gait
{
    // Put on a state that goes back to the Locomotion state, such as a moving pivot, to say where in the walk and
    // run cycle Locomotion picks up, so the legs carry on from where this state's clip leaves them. It sets
    // 'Locomotion Cycle Offset', which the controller uses as the Locomotion state's cycle offset. Locomotion starts
    // from the beginning of its cycle each time it's entered, plus that offset.
    //
    // It only sets the offset once the transition into this state has finished, and stops when the transition
    // out of it starts: changing a state's cycle offset while that state is playing makes it jump.
    public partial class LocomotionCycleOffsetStateMachineBehaviour : StateMachineBehaviour
    {
        internal const string CycleOffsetFieldName = nameof(_cycleOffset);

        [Tooltip("Where Locomotion's cycle picks up after this state (0 to 1): the point in the walk and run cycle " +
                 "where the legs are as this state's clip leaves them. For a mirrored copy of a state, about 0.5 " +
                 "further on. The character's clips settings can set it instead, for each pivot.")]
        [SerializeField, Range(0f, 1f)] float _cycleOffset;

        readonly AnimatorComponentCache<MovementAnimationRelayScript> _relay = new();

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator.IsInTransition(layerIndex))
                return;

            animator.SetFloat(AnimatorParameters.LocomotionCycleOffset.Id, GetCycleOffset(animator));
        }

        // The character's clips settings can set the offset for the pivot playing, as the base controller's value is
        // shared by every AnimatorOverrideController.
        float GetCycleOffset(Animator animator) =>
            _relay.TryGetSync(animator, out var sync) && sync.TryGetPlayingPivotCycleOffset(out var cycleOffset)
                ? cycleOffset
                : _cycleOffset;
    }
}
