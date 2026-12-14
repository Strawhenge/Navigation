using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // What NavigationLayerReader found in a controller's navigation layer: the clips and options to build it again,
    // and whether each gait tree could be read. A tree that can't be read is left alone by an update unless it's
    // replaced on purpose.
    sealed class NavigationLayerReading
    {
        public NavigationLayerReading(
            NavigationLayerArgs args,
            bool canReadLocomotion,
            bool canReadStrafing,
            IReadOnlyList<string> problems)
        {
            Args = args;
            CanReadLocomotion = canReadLocomotion;
            CanReadStrafing = canReadStrafing;
            Problems = problems;
        }

        public NavigationLayerArgs Args { get; }

        public bool CanReadLocomotion { get; }

        public bool CanReadStrafing { get; }

        public IReadOnlyList<string> Problems { get; }
    }
}
