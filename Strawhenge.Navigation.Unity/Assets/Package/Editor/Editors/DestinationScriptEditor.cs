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
        float _withinDistance;
        bool _leisurely;
        bool _strafe;
        Transform _movingTarget;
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

            // Used by every Go To button below.
            _speed = EditorGUILayout.FloatField("Speed", _speed);
            _withinDistance = EditorGUILayout.FloatField("Within Distance", _withinDistance);
            _leisurely = EditorGUILayout.Toggle("Leisurely", _leisurely);
            _strafe = EditorGUILayout.Toggle("Strafe", _strafe);

            EditorGUILayout.Separator();
            DrawFixedLocation();

            EditorGUILayout.Separator();
            DrawMovingTarget();

            EditorGUILayout.Separator();
            EditorGUI.BeginDisabledGroup(!Application.isPlaying);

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

        void DrawFixedLocation()
        {
            _location = EditorGUILayout.Vector3Field("Location", _location);
            if (GUILayout.Button("Set Current Location"))
            {
                _location = _target.transform.position;
            }

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);

            if (GUILayout.Button(ObjectNames.NicifyVariableName(nameof(DestinationArgs.GoToExactly))))
                GoTo(DestinationArgs.GoToExactly(_location));

            if (GUILayout.Button(ObjectNames.NicifyVariableName(nameof(DestinationArgs.GoToApproximately))))
                GoTo(DestinationArgs.GoToApproximately(_location));

            if (GUILayout.Button(ObjectNames.NicifyVariableName(nameof(DestinationController.IsLocationAccessible))))
            {
                _info = _target.DestinationController.IsLocationAccessible(_location, _leisurely).ToString();
            }

            EditorGUI.EndDisabledGroup();
        }

        void DrawMovingTarget()
        {
            _movingTarget = (Transform)EditorGUILayout.ObjectField(
                "Moving Target", _movingTarget, typeof(Transform), allowSceneObjects: true);

            EditorGUI.BeginDisabledGroup(!Application.isPlaying || _movingTarget == null);

            if (GUILayout.Button(ObjectNames.NicifyVariableName(nameof(DestinationArgs.GoToExactly))))
                GoTo(DestinationArgs.GoToExactly(_movingTarget));

            if (GUILayout.Button(ObjectNames.NicifyVariableName(nameof(DestinationArgs.GoToApproximately))))
                GoTo(DestinationArgs.GoToApproximately(_movingTarget));

            EditorGUI.EndDisabledGroup();
        }

        void GoTo(IDestinationArgsBuilder args)
        {
            _info = null;

            args.WithSpeed(_speed).WithinDistance(_withinDistance).Callback(Callback);

            if (_leisurely)
                args.Leisurely();

            if (_strafe)
                args.Strafe();

            _target.DestinationController.GoTo(args.Build());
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