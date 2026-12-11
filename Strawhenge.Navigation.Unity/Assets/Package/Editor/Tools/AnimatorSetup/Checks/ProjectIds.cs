using Strawhenge.Navigation.Unity.Editor.Ids;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The pivot, jump and landing assets the checker compares a controller's IDs with.
    sealed class ProjectIds
    {
        public ProjectIds(
            IReadOnlyList<IdAsset> pivots,
            IReadOnlyList<IdAsset> jumps,
            IReadOnlyList<IdAsset> landings)
        {
            Pivots = pivots;
            Jumps = jumps;
            Landings = landings;
        }

        public IReadOnlyList<IdAsset> Pivots { get; }

        public IReadOnlyList<IdAsset> Jumps { get; }

        public IReadOnlyList<IdAsset> Landings { get; }

        // Every pivot, jump and landing asset in the project.
        public static ProjectIds FromProject() =>
            new(ProjectAssets.Pivots(), ProjectAssets.Jumps(), ProjectAssets.Landings());
    }
}
