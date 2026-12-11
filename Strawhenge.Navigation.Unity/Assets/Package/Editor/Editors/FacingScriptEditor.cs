using Strawhenge.Navigation.Unity.Facing;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Editors
{
    // Play-mode buttons for trying facing targets in a scene: a transform (followed as it moves) or a fixed
    // position, and Clear. Shows what's being faced.
    [CustomEditor(typeof(FacingScript))]
    class FacingScriptEditor : UnityEditor.Editor
    {
        FacingScript _target;
        Transform _transformTarget;
        Vector3 _position;

        void OnEnable()
        {
            _target = (FacingScript)target;
            _position = _target.transform.position + _target.transform.forward * 5f;
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Separator();
            EditorGUILayout.LabelField("Facing", EditorStyles.boldLabel);

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);

            _transformTarget = (Transform)EditorGUILayout.ObjectField(
                new GUIContent("Transform", "Faced as it moves, until it's destroyed."),
                _transformTarget,
                typeof(Transform),
                allowSceneObjects: true);

            EditorGUI.BeginDisabledGroup(_transformTarget == null);
            if (GUILayout.Button("Set Transform"))
                _target.Set(_transformTarget);
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Separator();

            _position = EditorGUILayout.Vector3Field("Position", _position);

            if (GUILayout.Button("Set Position"))
                _target.Set(_position);

            EditorGUILayout.Separator();

            if (GUILayout.Button(nameof(FacingScript.Clear)))
                _target.Clear();

            EditorGUI.EndDisabledGroup();

            if (Application.isPlaying)
            {
                EditorGUILayout.Separator();
                EditorGUILayout.HelpBox(DescribeCurrent(), MessageType.Info);
            }
        }

        // Keeps the description up to date as a target moves.
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        string DescribeCurrent()
        {
            var current = _target.Current;

            if (ReferenceEquals(current, FacingTarget.None))
                return "Not facing anything.";

            return current.TryGetPosition(out var position)
                ? $"Facing {position}."
                : "Facing a transform that has been destroyed: nothing is faced.";
        }
    }
}
