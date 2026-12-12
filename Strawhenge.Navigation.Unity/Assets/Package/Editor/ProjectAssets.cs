using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Finds assets of a type anywhere in the project, packages included.
    static class ProjectAssets
    {
        public static IReadOnlyList<IdAsset> Pivots() => IdAssets<PivotScriptableObject>(x => x.Id);

        public static IReadOnlyList<IdAsset> Jumps() => IdAssets<JumpScriptableObject>(x => x.Id);

        public static IReadOnlyList<IdAsset> Landings() => IdAssets<LandingScriptableObject>(x => x.Id);

        public static IReadOnlyList<AnimatorController> AnimatorControllers() => Find<AnimatorController>();

        static IReadOnlyList<IdAsset> IdAssets<T>(Func<T, int> getId) where T : Object =>
            Find<T>()
                .Select(x => new IdAsset(x, getId(x)))
                .ToArray();

        static IReadOnlyList<T> Find<T>() where T : Object
        {
            var found = new List<T>();

            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                    found.Add(asset);
            }

            return found;
        }
    }
}
