using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation
{
    // What the Animator talks to, on its GameObject: its state machine behaviours' callbacks (pivots and landings
    // starting and ending, cycle offsets) and the clips' animation events (a jump wind-up's OnJumpLaunch). It passes
    // them on to the MovementAnimationSyncScript that drives the Animator, so that can go anywhere on the character,
    // such as on a child of its root. The sync script adds it at runtime and assigns itself: it isn't added by hand.
    [DisallowMultipleComponent]
    public sealed class MovementAnimationRelayScript : MonoBehaviour
    {
        MovementAnimationSyncScript _sync;

        // False while no sync script is assigned, or once it's destroyed.
        internal bool TryGetSync(out MovementAnimationSyncScript sync)
        {
            sync = _sync;
            return sync != null;
        }

        // False if another, live sync script is already assigned: an Animator has one.
        internal bool TrySetSync(MovementAnimationSyncScript sync)
        {
            if (_sync != null && _sync != sync)
                return false;

            _sync = sync;
            return true;
        }

        // The animation event on a jump wind-up's clip, where the character leaves the ground.
        internal void OnJumpLaunch()
        {
            if (_sync != null)
                _sync.LaunchJump();
        }

        // The Animator's GameObject was deactivated: nothing can play or finish a pivot or landing.
        void OnDisable()
        {
            if (_sync != null)
                _sync.OnAnimatorDisabled();
        }
    }
}