using FunctionalUtilities;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;

namespace Strawhenge.Navigation.Unity.Restrictions
{
    // One reason the character isn't moving as usual (MovementRestrictions.Disable or Hold). Release it when the
    // reason ends, including when its holder is disabled or destroyed: one that's never released keeps the character
    // restricted.
    public sealed class MovementRestriction
    {
        readonly MovementRestrictions _restrictions;

        internal MovementRestriction(
            MovementRestrictions restrictions,
            Maybe<LocomotionHold> hold,
            Maybe<DestinationPause> pause,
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

        // None without Locomotion, or for Disable.
        internal Maybe<LocomotionHold> Hold { get; }

        // None without Destination.
        internal Maybe<DestinationPause> Pause { get; }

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