using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // In-memory pivot, jump and landing assets with an ID, for the checker's tests. Destroy them in the tear-down.
    static class TestIdAssets
    {
        public static IdAsset Pivot(int id, string name = "Pivot") =>
            Create<PivotScriptableObject>(id, name, PivotScriptableObject.IdFieldName);

        public static IdAsset Jump(int id, string name = "Jump") =>
            Create<JumpScriptableObject>(id, name, JumpScriptableObject.IdFieldName);

        public static IdAsset Landing(int id, string name = "Landing") =>
            Create<LandingScriptableObject>(id, name, LandingScriptableObject.IdFieldName);

        static IdAsset Create<T>(int id, string name, string idFieldName) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;

            var serializedObject = new SerializedObject(asset);
            serializedObject.FindProperty(idFieldName).intValue = id;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            return new IdAsset(asset, id);
        }
    }
}
