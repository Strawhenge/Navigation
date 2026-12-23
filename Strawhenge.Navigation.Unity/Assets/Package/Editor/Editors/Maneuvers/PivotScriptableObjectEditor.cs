using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System.Collections.Generic;
using UnityEditor;

namespace Strawhenge.Navigation.Unity.Editor.Editors.Maneuvers
{
    [CustomEditor(typeof(PivotScriptableObject))]
    class PivotScriptableObjectEditor : IdScriptableObjectEditor
    {
        protected override string Kind => "pivot";

        protected override string IdFieldName => PivotScriptableObject.IdFieldName;

        protected override AnimatorParameter IdParameter => AnimatorParameters.PivotId;

        protected override IReadOnlyList<IdAsset> FindAllAssets() => ProjectAssets.Pivots();
    }
}
