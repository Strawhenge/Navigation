using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.Gait
{
    // Which way the legs face while strafing, for strafe clips that turn the legs round going backwards: the forward
    // and side directions step forwards with the legs turned towards the movement, and the back ones step backwards
    // with the legs turned the other way. A forward step blended with a backward step cancels out and slides the
    // feet, so the Strafing tree keeps the two sets in separate trees and 'Strafe Legs' cross-fades between them
    // (0 forward legs, 1 backward legs). The set changes with hysteresis on the strafe direction's angle from
    // forward: to the backward legs above one angle, back to the forward legs below a smaller one. So the two sets
    // only blend during the cross-fade, and a direction held between the angles keeps the set it arrived with.
    // Nothing allocates.
    sealed class StrafeLegs
    {
        // Below this length of strafe gait (a tenth of the walk's) the direction means nothing, so the set is kept.
        internal const float MinimumGait = 0.1f;

        internal bool IsBackward { get; private set; }

        // 'Strafe Legs': 0 for the forward legs, 1 for the backward legs, in between while cross-fading.
        internal float Blend { get; private set; }

        // gait: the strafe gait (x right, y forward). toBackwardAngle / toForwardAngle: degrees from forward, left and
        // right alike; a toForwardAngle above toBackwardAngle counts as toBackwardAngle. blendTime: how long the
        // cross-fade takes. snap: go straight to the set, as when Strafing isn't playing, where nothing would show
        // the cross-fade.
        internal void Update(
            Vector2 gait,
            float toBackwardAngle,
            float toForwardAngle,
            float blendTime,
            float deltaTime,
            bool snap)
        {
            if (gait.magnitude >= MinimumGait)
            {
                var angle = Vector2.Angle(Vector2.up, gait);

                if (IsBackward && angle < Mathf.Min(toForwardAngle, toBackwardAngle))
                    IsBackward = false;
                else if (!IsBackward && angle > toBackwardAngle)
                    IsBackward = true;
            }

            var target = IsBackward ? 1f : 0f;

            Blend = snap || blendTime <= 0f
                ? target
                : Mathf.MoveTowards(Blend, target, deltaTime / blendTime);
        }
    }
}
