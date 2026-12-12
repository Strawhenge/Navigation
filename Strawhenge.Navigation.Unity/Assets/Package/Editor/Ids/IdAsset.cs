using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Ids
{
    // A pivot, jump or landing asset and its ID.
    sealed class IdAsset
    {
        public IdAsset(Object asset, int id)
        {
            Asset = asset;
            Id = id;
        }

        public Object Asset { get; }

        public int Id { get; }
    }
}
