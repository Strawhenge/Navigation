using Strawhenge.Common.Unity;
using System.Collections.Generic;
using UnityEditor;

namespace Strawhenge.Navigation.Unity.Editor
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
