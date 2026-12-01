using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // An Animator controller, or an override controller and the controller underneath it, with the clips the
    // overrides put in place of the controller's. Characters share one base controller with an override per set of
    // clips, so the tools edit the base controller and read clips through this.
    sealed class ResolvedAnimatorController
    {
        // From the override nearest the controller to the one given: each overrides the clips of the one before.
        readonly IReadOnlyList<AnimatorOverrideController> _overrides;

        ResolvedAnimatorController(AnimatorController controller, IReadOnlyList<AnimatorOverrideController> overrides)
        {
            Controller = controller;
            _overrides = overrides;
        }

        public AnimatorController Controller { get; }

        public bool IsOverride => _overrides.Count > 0;

        // False if there's no controller underneath (an override with none set).
        public static bool TryResolve(
            RuntimeAnimatorController runtimeController,
            out ResolvedAnimatorController resolved)
        {
            var overrides = new List<AnimatorOverrideController>();
            var current = runtimeController;

            while (current is AnimatorOverrideController overrideController && !overrides.Contains(overrideController))
            {
                overrides.Insert(0, overrideController);
                current = overrideController.runtimeAnimatorController;
            }

            if (current is AnimatorController controller)
            {
                resolved = new ResolvedAnimatorController(controller, overrides);
                return true;
            }

            resolved = null;
            return false;
        }

        // The clip that plays in place of the controller's own.
        public AnimationClip ResolveClip(AnimationClip clip)
        {
            if (clip == null)
                return null;

            foreach (var overrideController in _overrides)
            {
                var replacement = overrideController[clip];
                if (replacement != null)
                    clip = replacement;
            }

            return clip;
        }
    }
}
