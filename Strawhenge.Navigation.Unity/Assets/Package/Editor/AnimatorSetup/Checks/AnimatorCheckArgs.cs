using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Editor
{
    // What the Animator controller checker checks.
    sealed class AnimatorCheckArgs
    {
        public AnimatorCheckArgs(
            ResolvedAnimatorController controller,
            ProjectIds projectIds = null,
            IReadOnlyList<ProfileIdSet> profileIdSets = null)
        {
            Controller = controller;
            ProjectIds = projectIds;
            ProfileIdSets = profileIdSets ?? Array.Empty<ProfileIdSet>();
        }

        public ResolvedAnimatorController Controller { get; }

        // The ID assets to compare the controller's IDs with; null to leave those checks out.
        public ProjectIds ProjectIds { get; }

        // Settings whose profiles the controller must be able to play.
        public IReadOnlyList<ProfileIdSet> ProfileIdSets { get; }
    }
}
