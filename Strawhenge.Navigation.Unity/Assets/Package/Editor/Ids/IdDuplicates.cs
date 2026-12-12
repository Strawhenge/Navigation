using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Ids
{
    static class IdDuplicates
    {
        // The assets, other than the one given, that have its ID.
        public static IReadOnlyList<IdAsset> SharingId(IEnumerable<IdAsset> assets, Object asset, int id) =>
            assets
                .Where(x => x.Id == id && x.Asset != asset)
                .ToArray();
    }
}
