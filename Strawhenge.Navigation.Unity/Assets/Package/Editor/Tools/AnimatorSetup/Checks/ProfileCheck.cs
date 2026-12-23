using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The IDs the characters' settings can ask for against the controller's transitions, and how the profiles pair
    // each foot's version of a pivot or jump.
    static class ProfileCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            var sets = context.Args.ProfileIdSets;
            if (sets.Count == 0)
                return;

            var layout = context.Layout;
            var pivots = sets.SelectMany(x => x.Pivots).ToArray();
            var jumps = sets.SelectMany(x => x.Jumps).ToArray();
            var strafeJumps = sets.SelectMany(x => x.StrafeJumps).ToArray();
            var landings = sets.SelectMany(x => x.Landings).ToArray();

            // Pivots and jumps are entered from Locomotion, strafe jumps from Strafing. Without the state, the layout
            // check reports it, and nothing can be checked against it.
            if (layout.Locomotion.HasSome(out var locomotion))
            {
                var pivotIds = IdsEnteredFrom(context, locomotion, AnimatorParameters.PivotId);
                var jumpIds = IdsEnteredFrom(context, locomotion, AnimatorParameters.JumpId);

                CheckEntered(context, pivots, pivotIds, "pivot", locomotion);
                CheckEntered(context, jumps, jumpIds, "jump", locomotion);
            }

            if (layout.Strafing.HasSome(out var strafing))
            {
                var strafeJumpIds = IdsEnteredFrom(context, strafing, AnimatorParameters.JumpId);
                CheckEntered(context, strafeJumps, strafeJumpIds, "strafe jump", strafing);
            }

            // Landings come from several states (falling, the jump states), so from anywhere.
            var anywhere = Maybe.None<AnimatorState>();
            var landingIds = IdsEnteredFrom(context, anywhere, AnimatorParameters.LandingId);
            CheckEntered(context, landings, landingIds, "landing", anywhere);

            CheckPairing(context, pivots, "pivot");
            CheckPairing(context, jumps.Concat(strafeJumps).ToArray(), "jump");

            CheckUnpaired(context, pivots, AnimatorParameters.PivotId, "Left Foot Planted Pivot");
            CheckUnpaired(context, jumps.Concat(strafeJumps).ToArray(), AnimatorParameters.JumpId,
                "Left Foot Planted Jump");
        }

        // The IDs transitions from the state are for; from anywhere without one.
        static HashSet<int> IdsEnteredFrom(
            AnimatorCheckContext context,
            Maybe<AnimatorState> source,
            AnimatorParameter idParameter)
        {
            var ids = new HashSet<int>();
            var hasSource = source.HasSome(out var sourceState);

            foreach (var walked in context.Transitions)
            {
                if ((!hasSource || walked.SourceState == sourceState) &&
                    AnimatorConditions.TryGetId(walked.Transition, idParameter, out var id))
                    ids.Add(id);
            }

            return ids;
        }

        static void CheckEntered(
            AnimatorCheckContext context,
            IEnumerable<ProfileId> profiles,
            HashSet<int> enteredIds,
            string kind,
            Maybe<AnimatorState> source)
        {
            var hasSource = source.HasSome(out var sourceState);
            var from = hasSource ? $" from '{sourceState.name}'" : string.Empty;
            var reported = new HashSet<int>();

            foreach (var profile in profiles)
            {
                foreach (var id in IdsOf(profile))
                {
                    if (enteredIds.Contains(id) || !reported.Add(id))
                        continue;

                    context.Error(
                        CheckFindingKind.ProfileIdWithoutTransition,
                        $"{profile.Source} plays {kind} ID {id}, but no transition{from} is for it, so it's " +
                        "skipped after the start timeout.",
                        hasSource ? sourceState : context.Controller);
                }
            }
        }

        // Every profile that plays an ID should pair it with the same left-foot version, or which version plays
        // depends on which profile matched.
        static void CheckPairing(AnimatorCheckContext context, IReadOnlyList<ProfileId> profiles, string kind)
        {
            foreach (var profile in profiles.Where(x => x.LeftFootPlantedId == x.Id))
            {
                context.Warning(
                    CheckFindingKind.PairedWithItself,
                    $"{profile.Source} pairs {kind} ID {profile.Id} with itself as its left-foot version.",
                    context.Controller);
            }

            foreach (var group in profiles.GroupBy(x => x.Id))
            {
                var pairings = group.Select(x => x.LeftFootPlantedId).Distinct().ToArray();
                if (pairings.Length < 2)
                    continue;

                var descriptions = string.Join("; ", group
                    .GroupBy(x => x.LeftFootPlantedId)
                    .Select(x => $"{DescribePairing(x.Key)} in {string.Join(", ", x.Select(y => y.Source))}"));

                context.Warning(
                    CheckFindingKind.InconsistentPairing,
                    $"{char.ToUpper(kind[0])}{kind.Substring(1)} ID {group.Key} is paired differently by different " +
                    $"profiles: {descriptions}.",
                    context.Controller);
            }
        }

        // States named '... Right Planted' and '... Left Planted' look like each foot's version of one clip; a
        // profile playing the right-foot one without the left is likely a missed field. A hint, by name.
        static void CheckUnpaired(
            AnimatorCheckContext context,
            IReadOnlyList<ProfileId> profiles,
            AnimatorParameter idParameter,
            string fieldName)
        {
            var idsByState = new Dictionary<string, int>();

            foreach (var walked in context.Transitions)
            {
                var state = walked.Transition.destinationState;

                if (state != null && AnimatorConditions.TryGetId(walked.Transition, idParameter, out var id))
                    idsByState[state.name] = id;
            }

            foreach (var entry in idsByState.Where(x => x.Key.EndsWith(FootVariantNames.RightPlantedSuffix)))
            {
                var leftName = entry.Key.Substring(0, entry.Key.Length - FootVariantNames.RightPlantedSuffix.Length) +
                               FootVariantNames.LeftPlantedSuffix;
                if (!idsByState.TryGetValue(leftName, out var leftId))
                    continue;

                foreach (var profile in profiles.Where(x => x.Id == entry.Value && x.LeftFootPlantedId != leftId))
                {
                    context.Info(
                        CheckFindingKind.UnpairedFootVariants,
                        $"'{entry.Key}' ({idParameter.Name} {entry.Value}) and '{leftName}' ({leftId}) look like " +
                        $"each foot's version of one clip, but {profile.Source} plays {entry.Value} without " +
                        $"'{fieldName}' set to {leftId}.",
                        context.Controller);
                }
            }
        }

        static string DescribePairing(int? leftFootPlantedId) =>
            leftFootPlantedId.HasValue ? $"left foot {leftFootPlantedId.Value}" : "no left-foot version";

        static IEnumerable<int> IdsOf(ProfileId profile)
        {
            yield return profile.Id;

            if (profile.LeftFootPlantedId is int leftFootPlantedId)
                yield return leftFootPlantedId;
        }
    }
}
