using Strawhenge.Common.Unity.Serialization;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    sealed class FakeAnimatorLayerList : IAnimatorLayerList
    {
        public FakeAnimatorLayerList(params string[] layerNames)
        {
            LayerNames = layerNames;
        }

        public IReadOnlyList<string> LayerNames { get; }
    }
}
