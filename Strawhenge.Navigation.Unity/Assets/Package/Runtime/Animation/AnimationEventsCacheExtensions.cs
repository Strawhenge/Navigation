using Strawhenge.Common.Unity.AnimatorBehaviours;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    static class AnimationEventsCacheExtensions
    {
        // For the state machine behaviours: the MovementAnimationSyncScript driving this Animator, through the
        // AnimationEventsScript it added to the Animator's GameObject. False before it has, or once it's destroyed.
        internal static bool TryGetSync(
            this AnimatorComponentCache<AnimationEventsScript> events,
            Animator animator,
            out MovementAnimationSyncScript sync)
        {
            if (events.TryGet(animator, out var script))
                return script.TryGetSync(out sync);

            sync = null;
            return false;
        }
    }
}
