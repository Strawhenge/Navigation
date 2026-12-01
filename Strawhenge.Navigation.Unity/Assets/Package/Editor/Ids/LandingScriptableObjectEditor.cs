using Strawhenge.Common.Unity;
using System.Collections.Generic;
using UnityEditor;

namespace Strawhenge.Navigation.Unity.Editor
{
    [CustomEditor(typeof(LandingScriptableObject))]
    class LandingScriptableObjectEditor : IdScriptableObjectEditor
    {
        protected override string Kind => "landing";

        protected override string IdFieldName => LandingScriptableObject.IdFieldName;

        protected override AnimatorParameter IdParameter => AnimatorParameters.LandingId;

        protected override IReadOnlyList<IdAsset> FindAllAssets() => ProjectAssets.Landings();
    }
}
