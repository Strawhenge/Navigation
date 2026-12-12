using Strawhenge.Common.Unity.AnimatorBehaviours;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation
{
    static class MovementAnimationRelayCacheExtensions
    {
        // For the state machine behaviours: the MovementAnimationSyncScript driving this Animator, through the
        // MovementAnimationRelayScript it added to the Animator's GameObject. False before it has, or once it's
        // destroyed.
        internal static bool TryGetSync(
            this AnimatorComponentCache<MovementAnimationRelayScript> relay,
            Animator animator,
            out MovementAnimationSyncScript sync)
        {
            if (relay.TryGet(animator, out var script))
                return script.TryGetSync(out sync);

            sync = null;
            return false;
        }
    }
}
