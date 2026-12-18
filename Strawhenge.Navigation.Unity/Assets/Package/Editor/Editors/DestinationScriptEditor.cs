using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity.Editor.Editors
{
    [CustomEditor(typeof(DestinationScript))]
    class DestinationScriptEditor : UnityEditor.Editor
    {
        DestinationScript _target;
        Vector3 _location;
        float _speed = 1;
        bool _leisurely;
        bool _strafe;
        Transform _movingTarget;
        float _withinDistance = 2;
        bool _requireCompletePath;
        string _info;

        void OnEnable()
        {
            _target = _target ??= target as DestinationScript;
            _location = _target!.transform.position;
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            DrawObstacleWarnings();

            EditorGUILayout.Separator();
            EditorGUILayout.LabelField("Destination Controller", EditorStyles.boldLabel);

            _location = EditorGUILayout.Vector3Field("Location", _location);
            if (GUILayout.Button("Set Current Location"))
            {
                _location = _target.transform.position;
            }

            _speed = EditorGUILayout.FloatField("Speed", _speed);
            _leisurely = EditorGUILayout.Toggle("Leisurely", _leisurely);
            _strafe = EditorGUILayout.Toggle("Strafe", _strafe);

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);
            EditorGUILayout.Separator();

            if (GUILayout.Button(nameof(DestinationControllerExtensions.GoToExactly)))
            {
                _info = null;
                _target.DestinationController.GoToExactly(_location, _speed, Callback, _leisurely, _strafe);
            }

            if (GUILayout.Button(nameof(DestinationControllerExtensions.GoToApproximately)))
            {
                _info = null;
                _target.DestinationController.GoToApproximately(_location, _speed, Callback, _leisurely, _strafe);
            }

            DrawMovingTarget();

            if (GUILayout.Button(nameof(DestinationController.IsLocationAccessible)))
            {
                _info = _target.DestinationController.IsLocationAccessible(_location, _leisurely).ToString();
            }

            if (GUILayout.Button(nameof(DestinationController.Cancel)))
            {
                _target.DestinationController.Cancel();
            }

            EditorGUI.EndDisabledGroup();

            if (Application.isPlaying)
            {
                var controller = _target.DestinationController;
                EditorGUILayout.Separator();
                EditorGUILayout.HelpBox(
                    $"Pauses held: {controller.PauseCount}. Paused: {controller.IsPaused}. Active: {controller.IsActive}. " +
                    $"Maneuvers disabled: {controller.AreManeuversDisabled}.",
                    MessageType.None);
            }

            if (_info != null)
            {
                EditorGUILayout.Separator();
                EditorGUILayout.HelpBox(_info, MessageType.Info);
            }
        }

        // Uses the speed, leisurely and strafe fields above too.
        void DrawMovingTarget()
        {
            EditorGUILayout.Separator();
            _movingTarget = (Transform)EditorGUILayout.ObjectField(
                "Moving Target", _movingTarget, typeof(Transform), allowSceneObjects: true);
            _withinDistance = EditorGUILayout.FloatField("Within Distance", _withinDistance);
            _requireCompletePath = EditorGUILayout.Toggle("Require Complete Path", _requireCompletePath);

            EditorGUI.BeginDisabledGroup(_movingTarget == null);

            if (GUILayout.Button("Go To Moving Target"))
            {
                _info = null;

                var args = DestinationArgs
                    .GoToApproximately(_movingTarget)
                    .WithSpeed(_speed)
                    .WithinDistance(_withinDistance)
                    .Callback(Callback);

                if (_requireCompletePath)
                    args.RequireCompletePath();

                if (_leisurely)
                    args.Leisurely();

                if (_strafe)
                    args.Strafe();

                _target.DestinationController.GoTo(args.Build());
            }

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.Separator();
        }

        // The obstacle stands in for the agent while it's off, so it mustn't carve: the character would stand in its
        // own hole when its next trip starts. Unity also warns when the two start out active on one GameObject.
        void DrawObstacleWarnings()
        {
            if (serializedObject.FindProperty("_navMeshObstacle").objectReferenceValue is not NavMeshObstacle obstacle)
                return;

            if (obstacle.carving)
            {
                EditorGUILayout.HelpBox(
                    "The NavMesh Obstacle has Carve on. Turn it off: a hole under the character stops its next " +
                    "trip from starting where it stands.",
                    MessageType.Warning);
            }

            if (Application.isPlaying ||
                serializedObject.FindProperty("_navMeshAgent").objectReferenceValue is not NavMeshAgent agent)
                return;

            if (agent.enabled && obstacle.enabled && agent.gameObject == obstacle.gameObject)
            {
                EditorGUILayout.HelpBox(
                    "The NavMesh Agent and NavMesh Obstacle are both enabled, which Unity warns about when the " +
                    "scene loads. Start with the agent disabled: trips enable it.",
                    MessageType.Warning);
            }
        }

        // Keeps the pause state up to date.
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        void Callback(DestinationResult result)
        {
            var stringBuilder = new StringBuilder();

            stringBuilder.AppendLine($"{nameof(result.IsAtDestination)}: {result.IsAtDestination}");
            stringBuilder.AppendLine($"{nameof(result.IsDestinationInaccessible)}: {result.IsDestinationInaccessible}");
            stringBuilder.AppendLine($"{nameof(result.IsTargetLost)}: {result.IsTargetLost}");
            stringBuilder.AppendLine($"{nameof(result.IsCancelled)}: {result.IsCancelled}");
            stringBuilder.AppendLine($"{nameof(result.HasNewDestination)}: {result.HasNewDestination}");

            _info = stringBuilder.ToString();
        }
    }
}