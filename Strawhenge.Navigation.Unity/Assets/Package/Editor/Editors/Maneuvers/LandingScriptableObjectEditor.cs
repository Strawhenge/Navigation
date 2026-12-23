using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using System.Collections.Generic;
using UnityEditor;

namespace Strawhenge.Navigation.Unity.Editor.Editors.Maneuvers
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
