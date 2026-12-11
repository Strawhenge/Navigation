using Strawhenge.Common.Unity.AnimatorBehaviours;
using Strawhenge.Common.Unity;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.Gait
{
    // Put on both the Locomotion and the Strafing state, to keep their walk and run cycles in step, so switching
    // between them (strafe turned on or off) carries on with the same foot landing rather than jumping to another
    // point in the stride. While its state plays, it keeps the other state's cycle offset parameter ('Strafe Cycle
    // Offset' or 'Locomotion Cycle Offset') at where its own cycle is, plus a phase shift. The other state starts
    // from the beginning of its cycle each time it's entered, plus that offset.
    //
    // Its own cycle counts its own state's cycle offset parameter, which Unity leaves out of the state's normalised
    // time. It only sets the other state's offset outside a transition: changing a state's cycle offset while that
    // state is playing makes it jump, and during a transition between the two, both are playing.
    public partial class CycleSyncStateMachineBehaviour : StateMachineBehaviour
    {
        internal const string StateFieldName = nameof(_state);

        [Tooltip("The state this behaviour is on. It keeps the other one in step with it.")]
        [SerializeField] CycleSyncState _state;

        [Tooltip("Added to this state's cycle (0 to 1) to get the other state's: where a foot lands in the other " +
                 "state's clips, minus where the same foot lands in this state's. The behaviour on the other state " +
                 "takes the opposite shift. The character's clips settings can set it instead.")]
        [SerializeField, Range(-1f, 1f)] float _phaseShift;

        readonly AnimatorComponentCache<MovementAnimationRelayScript> _relay = new();

        internal CycleSyncState State => _state;

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator.IsInTransition(layerIndex))
                return;

            var ownOffset = animator.GetFloat(OwnCycleOffset.Id);
            var otherCycle = Mathf.Repeat(stateInfo.normalizedTime + ownOffset + GetPhaseShift(animator), 1f);

            animator.SetFloat(OtherCycleOffset.Id, otherCycle);
        }

        // The character's clips settings can set the strafe phase shift, as the base controller's value is shared by
        // every AnimatorOverrideController. It's the Locomotion side's shift; the Strafing side takes the opposite.
        float GetPhaseShift(Animator animator)
        {
            if (!_relay.TryGetSync(animator, out var sync) || sync.StrafePhaseShift is not float strafePhaseShift)
                return _phaseShift;

            return _state == CycleSyncState.Locomotion
                ? strafePhaseShift
                : -strafePhaseShift;
        }

        AnimatorParameter OwnCycleOffset =>
            _state == CycleSyncState.Locomotion
                ? AnimatorParameters.LocomotionCycleOffset
                : AnimatorParameters.StrafeCycleOffset;

        AnimatorParameter OtherCycleOffset =>
            _state == CycleSyncState.Locomotion
                ? AnimatorParameters.StrafeCycleOffset
                : AnimatorParameters.LocomotionCycleOffset;
    }
}
