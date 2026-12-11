using Strawhenge.Common.Unity.Editor.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // Builds the package's navigation layer (NavigationLayerGenerator) into an existing controller, from the clips
    // given: into a new layer, or in place of an existing layer's contents (the base layer, usually), so a
    // controller with other layers needn't be made again. Clips left out leave their state or blend tree child
    // empty.
    class CreateNavigationLayerWizard : ScriptableWizard
    {
        const string Name = "Navigation Animator Layer";

        [SerializeField] AnimatorController _animatorController;
        [SerializeField] int _layerChoice;
        [SerializeField] string _newLayerName = NavigationLayerGenerator.DefaultLayerName;
        [SerializeField] bool _replaceContents;

        [SerializeField] AnimationClip _idle;
        [SerializeField] AnimationClip _walk;
        [SerializeField] AnimationClip _run;
        [SerializeField] AnimationClip _sprint;

        [SerializeField] AnimationClip _airborne;
        [SerializeField] AnimationClip _falling;

        [SerializeField] bool _strafeUsesLocomotionClips;
        [SerializeField] bool _mirrorStrafeLeft;
        [SerializeField] AnimationClip _strafeIdle;
        [SerializeField] StrafeRingClips _strafeWalk = new();
        [SerializeField] StrafeRingClips _strafeRun = new();

        SerializedObject _serializedWizard;
        AnimatorController _layersReadFrom;
        string[] _layerChoices = { };
        readonly List<string> _warnings = new();
        Vector2 _scroll;

        [MenuItem("Strawhenge/Navigation/" + Name)]
        static void ShowWizard() => DisplayWizard<CreateNavigationLayerWizard>(Name, "Create");

        // The last choice adds a new layer; the others are the controller's layers, by index.
        bool AddsNewLayer => _animatorController == null || _layerChoice >= _animatorController.layers.Length;

        void OnEnable()
        {
            _serializedWizard = new SerializedObject(this);
            _animatorController = LastUsed.AnimatorController;
            Validate();
        }

        void OnWizardUpdate() => Validate();

        protected override bool DrawWizardGUI()
        {
            _serializedWizard.Update();
            EditorGUI.BeginChangeCheck();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            // Drawn straight to the fields, as the layer choices depend on the controller chosen.
            _animatorController = (AnimatorController)EditorGUILayout.ObjectField(
                "Animator Controller", _animatorController, typeof(AnimatorController), allowSceneObjects: false);
            RefreshLayerChoices();

            if (_animatorController != null)
            {
                _layerChoice = EditorGUILayout.Popup(
                    new GUIContent("Layer", "A layer whose contents to replace, or a new layer."),
                    _layerChoice,
                    _layerChoices);

                if (AddsNewLayer)
                {
                    _newLayerName = EditorGUILayout.TextField("New Layer Name", _newLayerName);
                }
                else if (!NavigationLayerGenerator.IsEmpty(_animatorController, _layerChoice))
                {
                    _replaceContents = EditorGUILayout.Toggle(
                        new GUIContent("Replace This Layer's Contents", "Everything in the layer is removed first."),
                        _replaceContents);
                }
            }

            _serializedWizard.Update();

            foreach (var warning in _warnings)
                EditorGUILayout.HelpBox(warning, MessageType.Warning);

            Header("Locomotion");
            Field(nameof(_idle), "Idle");
            Field(nameof(_walk), "Walk", "Also played slower, down to the slowest walk.");
            Field(nameof(_run), "Run");
            Field(nameof(_sprint), "Sprint");

            Header("Jumping");
            Field(nameof(_airborne), "Airborne");
            Field(nameof(_falling), "Falling");

            Header("Strafing");
            Field(nameof(_strafeUsesLocomotionClips), "Use Locomotion Clips",
                "Use Locomotion's idle, walk and run for Strafing's idle, walk forward and run forward.");
            Field(nameof(_mirrorStrafeLeft), "Mirror Right Side",
                "Use the right, forward right and back right clips, mirrored, for the left side.");

            if (!_strafeUsesLocomotionClips)
                Field(nameof(_strafeIdle), "Idle");

            Ring(nameof(_strafeWalk), "Walk");
            Ring(nameof(_strafeRun), "Run");

            EditorGUILayout.EndScrollView();

            var changed = EditorGUI.EndChangeCheck();
            _serializedWizard.ApplyModifiedPropertiesWithoutUndo();

            return changed;
        }

        void OnWizardCreate()
        {
            var controller = _animatorController;
            int layerIndex;

            if (AddsNewLayer)
            {
                layerIndex = NavigationLayerGenerator.AddLayer(controller, _newLayerName.Trim());
            }
            else
            {
                layerIndex = _layerChoice;
                NavigationLayerGenerator.ClearLayer(controller, layerIndex);
            }

            NavigationLayerGenerator.BuildLayer(controller, layerIndex, CreateArgs());

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = controller;
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);
        }

        NavigationLayerArgs CreateArgs() => new()
        {
            Idle = _idle,
            Walk = _walk,
            Run = _run,
            Sprint = _sprint,
            Airborne = _airborne,
            Falling = _falling,
            StrafeIdle = _strafeIdle,
            StrafeWalk = _strafeWalk,
            StrafeRun = _strafeRun,
            StrafeUsesLocomotionClips = _strafeUsesLocomotionClips,
            MirrorStrafeLeft = _mirrorStrafeLeft
        };

        // The layer choices follow the controller: when it changes, the choice goes to the layer that already has
        // the navigation parts, else the base layer.
        void RefreshLayerChoices()
        {
            if (_layersReadFrom == _animatorController && _layerChoices.Length > 0)
                return;

            _layersReadFrom = _animatorController;

            if (_animatorController == null)
            {
                _layerChoices = Array.Empty<string>();
                return;
            }

            _layerChoices = _animatorController.layers
                .Select((x, i) => $"Replace '{x.name}'" + (i == 0 ? " (base layer)" : string.Empty))
                .Append("Add New Layer")
                .ToArray();

            var layout = NavigationAnimatorLayout.Find(_animatorController);
            _layerChoice = layout.Locomotion.HasSome() ? layout.LayerIndex : 0;
            _replaceContents = false;
        }

        void Validate()
        {
            helpString = "Builds Locomotion, Strafing, and Pivot, Landing and Jumping sub-state machines into a " +
                         "layer, and adds the parameters it needs. Add pivots, jumps and landings to it with their " +
                         "own tools.";

            RefreshLayerChoices();
            FindWarnings();

            errorString = FindProblem();
            isValid = errorString.Length == 0;
        }

        string FindProblem()
        {
            if (_animatorController == null)
                return "Choose an Animator controller.";

            if (AddsNewLayer)
            {
                return _newLayerName == null || _newLayerName.Trim().Length == 0
                    ? "Enter a name for the new layer."
                    : string.Empty;
            }

            if (!NavigationLayerGenerator.IsEmpty(_animatorController, _layerChoice) && !_replaceContents)
                return $"Tick '{ObjectNames.NicifyVariableName(nameof(_replaceContents))}' to replace it.";

            return string.Empty;
        }

        void FindWarnings()
        {
            _warnings.Clear();

            if (_animatorController == null)
                return;

            var layers = _animatorController.layers;

            if (!AddsNewLayer && !NavigationLayerGenerator.IsEmpty(_animatorController, _layerChoice))
            {
                var root = layers[_layerChoice].stateMachine;
                var states = AnimatorControllerWalker.States(root).Count();
                var subStateMachines = AnimatorControllerWalker.StateMachines(root).Count() - 1;

                _warnings.Add(
                    $"Everything in '{layers[_layerChoice].name}' is removed first: {states} state(s) and " +
                    $"{subStateMachines} sub-state machine(s), with their transitions and blend trees, including " +
                    "any pivots, jumps and landings added to it. Unity's undo doesn't cover this reliably: commit " +
                    "the controller first. The layer's name, weight, mask and blending, and the other layers, stay.");
            }

            if (!AddsNewLayer)
            {
                foreach (var synced in layers.Where(x => x.syncedLayerIndex == _layerChoice))
                {
                    _warnings.Add(
                        $"Layer '{synced.name}' is synced to '{layers[_layerChoice].name}': its motion overrides are " +
                        "for the states being replaced, and are lost.");
                }
            }

            var layout = NavigationAnimatorLayout.Find(_animatorController);
            if (layout.Locomotion.HasSome() && (AddsNewLayer || layout.LayerIndex != _layerChoice))
            {
                _warnings.Add(
                    $"Layer '{layers[layout.LayerIndex].name}' already has the navigation parts, so the controller " +
                    "would have two. Replace that layer instead.");
            }

            foreach (var expected in AnimatorParameterContract.Parameters)
            {
                var parameter = Array.Find(_animatorController.parameters, x => x.name == expected.Name);
                if (parameter != null && parameter.type != expected.Type)
                {
                    _warnings.Add(
                        $"Parameter '{expected.Name}' is {parameter.type}, but needs to be {expected.Type}. It's " +
                        "left as it is: change it yourself.");
                }
            }
        }

        void Ring(string fieldName, string label)
        {
            var ring = _serializedWizard.FindProperty(fieldName);

            foreach (var direction in StrafeDirections.All)
            {
                if (direction == StrafeDirection.Forward && _strafeUsesLocomotionClips)
                    continue;

                if (_mirrorStrafeLeft && StrafeDirections.IsLeft(direction))
                    continue;

                EditorGUILayout.PropertyField(
                    ring.FindPropertyRelative(StrafeRingClips.FieldName(direction)),
                    new GUIContent($"{label} {ObjectNames.NicifyVariableName(direction.ToString())}"));
            }
        }

        void Field(string fieldName, string label, string tooltip = null) =>
            EditorGUILayout.PropertyField(_serializedWizard.FindProperty(fieldName), new GUIContent(label, tooltip));

        static void Header(string label)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }
    }
}
