using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The controller's pivot, jump and landing IDs against the assets that have them.
    static class IdCheck
    {
        // Condition thresholds are floats, which hold whole numbers exactly only up to here.
        const int LargestExactId = 16777216;

        public static void Run(AnimatorCheckContext context)
        {
            CheckTooLarge(context, AnimatorParameters.PivotId);
            CheckTooLarge(context, AnimatorParameters.JumpId);
            CheckTooLarge(context, AnimatorParameters.LandingId);

            if (!context.Args.ProjectIds.HasSome(out var ids))
                return;

            Check(context, AnimatorParameters.PivotId, ids.Pivots, "pivot");
            Check(context, AnimatorParameters.JumpId, ids.Jumps, "jump");
            Check(context, AnimatorParameters.LandingId, ids.Landings, "landing");
        }

        static void CheckTooLarge(AnimatorCheckContext context, AnimatorParameter idParameter)
        {
            foreach (var walked in context.Transitions)
            {
                if (AnimatorConditions.TryGetId(walked.Transition, idParameter, out var id) &&
                    Mathf.Abs(id) > LargestExactId)
                {
                    context.Error(
                        CheckFindingKind.IdTooLarge,
                        $"{walked.Describe()} is for {idParameter.Name} {id}, which is too large for a condition " +
                        "to compare exactly.",
                        walked.Context);
                }
            }
        }

        static void Check(
            AnimatorCheckContext context,
            AnimatorParameter idParameter,
            IReadOnlyList<IdAsset> assets,
            string kind)
        {
            var assetIds = new HashSet<int>(assets.Select(x => x.Id));
            var reported = new HashSet<int>();

            foreach (var walked in context.Transitions)
            {
                if (!AnimatorConditions.TryGetId(walked.Transition, idParameter, out var id) ||
                    assetIds.Contains(id) ||
                    !reported.Add(id))
                    continue;

                context.Warning(
                    CheckFindingKind.IdWithoutAsset,
                    $"{walked.Describe()} is for {idParameter.Name} {id}, which no {kind} asset has, so it never " +
                    "plays.",
                    walked.Context);
            }

            foreach (var group in assets.GroupBy(x => x.Id).Where(x => x.Count() > 1))
            {
                var names = string.Join(", ", group.Select(x => $"'{x.Asset.name}'"));

                context.Warning(
                    CheckFindingKind.DuplicateAssetId,
                    $"The {kind}s {names} all have ID {group.Key}, so the Animator can't tell them apart.",
                    group.First().Asset);
            }

            foreach (var asset in assets.Where(x => Mathf.Abs(x.Id) > LargestExactId))
            {
                context.Error(
                    CheckFindingKind.IdTooLarge,
                    $"The {kind} '{asset.Asset.name}' has ID {asset.Id}, which is too large for a condition to " +
                    "compare exactly.",
                    asset.Asset);
            }
        }
    }
}
