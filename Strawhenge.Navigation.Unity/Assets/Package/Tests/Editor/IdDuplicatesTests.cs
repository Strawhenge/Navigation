using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // Two assets of a type with one ID can't be told apart by the Animator, so the ID inspector warns about them.
    public class IdDuplicatesTests
    {
        PivotScriptableObject _asset;
        PivotScriptableObject _copy;
        PivotScriptableObject _other;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<PivotScriptableObject>();
            _copy = ScriptableObject.CreateInstance<PivotScriptableObject>();
            _other = ScriptableObject.CreateInstance<PivotScriptableObject>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_asset);
            Object.DestroyImmediate(_copy);
            Object.DestroyImmediate(_other);
        }

        [Test]
        public void Finds_the_other_assets_with_the_same_id()
        {
            var assets = new[] { new IdAsset(_asset, 1), new IdAsset(_copy, 1), new IdAsset(_other, 2) };

            var sharingId = IdDuplicates.SharingId(assets, _asset, 1);

            Assert.AreEqual(1, sharingId.Count);
            Assert.AreSame(_copy, sharingId[0].Asset);
        }

        [Test]
        public void Finds_none_when_the_id_is_unique()
        {
            var assets = new[] { new IdAsset(_asset, 1), new IdAsset(_other, 2) };

            CollectionAssert.IsEmpty(IdDuplicates.SharingId(assets, _asset, 1));
        }
    }
}
