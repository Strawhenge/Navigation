using Strawhenge.Navigation.Unity.Destination;

namespace Strawhenge.Navigation.Unity
{
    // One reason the character isn't moving as usual (MovementRestrictions.Disable or Hold). Release it when the
    // reason ends, including when its holder is disabled or destroyed: one that's never released keeps the character
    // restricted.
    public sealed class MovementRestriction
    {
        readonly MovementRestrictions _restrictions;

        internal MovementRestriction(
            MovementRestrictions restrictions,
            LocomotionHold hold,
            DestinationPause pause,
            bool disables,
            bool appliesRootMotion)
        {
            _restrictions = restrictions;
            Hold = hold;
            Pause = pause;
            Disables = disables;
            AppliesRootMotion = appliesRootMotion;
        }

        public bool IsReleased { get; private set; }

        // Null without Locomotion, or for Disable.
        internal LocomotionHold Hold { get; }

        // Null without Destination.
        internal DestinationPause Pause { get; }

        internal bool Disables { get; }

        internal bool AppliesRootMotion { get; }

        // Releasing again does nothing.
        public void Release()
        {
            if (IsReleased)
                return;

            IsReleased = true;
            _restrictions.Release(this);
        }
    }
}