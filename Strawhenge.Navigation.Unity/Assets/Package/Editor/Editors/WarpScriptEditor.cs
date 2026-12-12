using Strawhenge.Navigation.Unity.Warp;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Editors
{
    // Play-mode buttons for trying warps in a scene: to a target transform, or to a position with an optional
    // facing. Shows what the next warp would go through.
    [CustomEditor(typeof(WarpScript))]
    class WarpScriptEditor : UnityEditor.Editor
    {
        WarpScript _target;
        Transform _warpTarget;
        Vector3 _position;
        bool _setRotation;
        float _yaw;

        void OnEnable()
        {
            _target = (WarpScript)target;
            UseCurrentPosition();
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Separator();
            EditorGUILayout.LabelField("Warp", EditorStyles.boldLabel);

            _warpTarget = (Transform)EditorGUILayout.ObjectField(
                new GUIContent("Target", "Warps to its position and rotation. Leave empty to use the fields below."),
                _warpTarget,
                typeof(Transform),
                allowSceneObjects: true);

            EditorGUI.BeginDisabledGroup(_warpTarget != null);

            _position = EditorGUILayout.Vector3Field("Position", _position);
            _setRotation = EditorGUILayout.Toggle("Set Rotation", _setRotation);

            EditorGUI.BeginDisabledGroup(!_setRotation);
            _yaw = EditorGUILayout.FloatField("Y Angle", _yaw);
            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("Use Current Position"))
                UseCurrentPosition();

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);
            EditorGUILayout.Separator();

            if (GUILayout.Button(nameof(WarpScript.Warp)))
                Warp();

            EditorGUI.EndDisabledGroup();

            if (Application.isPlaying)
            {
                EditorGUILayout.Separator();
                EditorGUILayout.HelpBox($"The next warp goes through {DescribeRoute()}.", MessageType.Info);
            }
        }

        // Keeps the route up to date as Destination and Locomotion take turns.
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        void Warp()
        {
            if (_warpTarget != null)
            {
                _target.Warp(_warpTarget.position, _warpTarget.rotation);
                return;
            }

            _target.Warp(_position, _setRotation ? Quaternion.Euler(0f, _yaw, 0f) : null);
        }

        void UseCurrentPosition()
        {
            var transform = _target.transform;
            _position = transform.position;
            _yaw = transform.eulerAngles.y;
        }

        string DescribeRoute()
        {
            var throughDestination = _target.WarpsThroughDestination;
            var throughLocomotion = _target.WarpsThroughLocomotion;

            if (throughDestination && throughLocomotion)
                return "Destination, then Locomotion";

            if (throughDestination)
                return "Destination (on a trip)";

            if (throughLocomotion)
                return "Locomotion";

            return "the transform (neither Destination nor Locomotion is moving the character)";
        }
    }
}
