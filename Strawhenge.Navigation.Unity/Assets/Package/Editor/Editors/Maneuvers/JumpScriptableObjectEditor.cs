using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using System.Collections.Generic;
using UnityEditor;

namespace Strawhenge.Navigation.Unity.Editor.Editors.Maneuvers
{
    [CustomEditor(typeof(JumpScriptableObject))]
    class JumpScriptableObjectEditor : IdScriptableObjectEditor
    {
        protected override string Kind => "jump";

        protected override string IdFieldName => JumpScriptableObject.IdFieldName;

        protected override AnimatorParameter IdParameter => AnimatorParameters.JumpId;

        protected override IReadOnlyList<IdAsset> FindAllAssets() => ProjectAssets.Jumps();
    }
}
