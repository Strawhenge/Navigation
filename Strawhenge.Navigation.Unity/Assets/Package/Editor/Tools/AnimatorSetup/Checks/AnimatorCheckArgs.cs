using FunctionalUtilities;
using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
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
            ProjectIds = projectIds ?? Maybe.None<ProjectIds>();
            ProfileIdSets = profileIdSets ?? Array.Empty<ProfileIdSet>();
        }

        public ResolvedAnimatorController Controller { get; }

        // The ID assets to compare the controller's IDs with; None to leave those checks out.
        public Maybe<ProjectIds> ProjectIds { get; }

        // Settings whose profiles the controller must be able to play.
        public IReadOnlyList<ProfileIdSet> ProfileIdSets { get; }
    }
}
