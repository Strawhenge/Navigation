using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Ids
{
    // Creates pivot, jump and landing assets with their ID: the add tools give each a free one.
    static class IdAssetFactory
    {
        public static T Create<T>(string path, int id, string idFieldName) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();

            var serializedAsset = new SerializedObject(asset);
            serializedAsset.FindProperty(idFieldName).intValue = id;
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
