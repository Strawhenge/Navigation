using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The IDs a character's locomotion or destination settings can ask the Animator to play. Profiles with no
    // asset (no ID) are left out: the runtime skips them, with a warning.
    sealed class ProfileIdSet
    {
        public ProfileIdSet(
            IReadOnlyList<ProfileId> pivots,
            IReadOnlyList<ProfileId> jumps,
            IReadOnlyList<ProfileId> strafeJumps,
            IReadOnlyList<ProfileId> landings)
        {
            Pivots = pivots;
            Jumps = jumps;
            StrafeJumps = strafeJumps;
            Landings = landings;
        }

        // Pivots: entered from Locomotion.
        public IReadOnlyList<ProfileId> Pivots { get; }

        // Jumps played while not strafing: entered from Locomotion.
        public IReadOnlyList<ProfileId> Jumps { get; }

        // Jumps played while strafing: entered from Strafing.
        public IReadOnlyList<ProfileId> StrafeJumps { get; }

        public IReadOnlyList<ProfileId> Landings { get; }

        public static ProfileIdSet From(ILocomotionSettings settings, string name) => new(
            FootVariantIds(settings.StationaryPivots, $"{name}, Stationary Pivots", x => x.Id)
                .Concat(FootVariantIds(settings.StartPivots, $"{name}, Start Pivots", x => x.Id))
                .Concat(FootVariantIds(settings.MovingPivots, $"{name}, Moving Pivots", x => x.Id))
                .ToArray(),
            FootVariantIds(settings.Jumps, $"{name}, Jumps", x => x.Id).ToArray(),
            FootVariantIds(settings.StrafeJumps, $"{name}, Strafe Jumps", x => x.Id).ToArray(),
            LandingIds(settings.JumpLandings, $"{name}, Jump Landings")
                .Concat(LandingIds(settings.FallLandings, $"{name}, Fall Landings"))
                .ToArray());

        public static ProfileIdSet From(IDestinationSettings settings, string name) => new(
            FootVariantIds(settings.StationaryPivots, $"{name}, Stationary Pivots", x => x.Id)
                .Concat(FootVariantIds(settings.MovingPivots, $"{name}, Moving Pivots", x => x.Id))
                .ToArray(),
            FootVariantIds(settings.Jumps, $"{name}, Jumps", x => x.Id).ToArray(),
            FootVariantIds(settings.StrafeJumps, $"{name}, Strafe Jumps", x => x.Id).ToArray(),
            LandingIds(settings.JumpLandings, $"{name}, Jump Landings")
                .Concat(LandingIds(settings.FallLandings, $"{name}, Fall Landings"))
                .ToArray());

        static IEnumerable<ProfileId> FootVariantIds<T>(
            IEnumerable<T> profiles,
            string source,
            Func<T, FootVariantId?> getId)
        {
            foreach (var profile in profiles ?? Array.Empty<T>())
            {
                if (getId(profile) is FootVariantId id)
                    yield return new ProfileId(source, id.Id, id.LeftFootPlantedId);
            }
        }

        static IEnumerable<ProfileId> LandingIds(IEnumerable<ILandingProfile> profiles, string source)
        {
            foreach (var profile in profiles ?? Array.Empty<ILandingProfile>())
            {
                if (profile.Id is int id)
                    yield return new ProfileId(source, id);
            }
        }
    }
}
