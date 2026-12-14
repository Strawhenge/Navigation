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
    // empty. For a controller that already has a navigation layer, the first choice updates it in place
    // (NavigationLayerUpdater): the fields are loaded from it (NavigationLayerReader), so changing a clip or an
    // option and running it changes only that, leaving its pivots, jumps and landings.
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
        [SerializeField] bool _strafeLegsTurnRound = true;
        [SerializeField] AnimationClip _strafeIdle;
        [SerializeField] StrafeRingClips _strafeWalk = new();
        [SerializeField] StrafeRingClips _strafeRun = new();

        [SerializeField] bool _replaceLocomotionTree;
        [SerializeField] bool _replaceStrafingTree;

        SerializedObject _serializedWizard;
        AnimatorController _layersReadFrom;
        string[] _layerChoices = { };
        bool _hasNavigationLayer;
        NavigationLayerReading _reading;
        AnimatorController _readFrom;
        readonly List<string> _warnings = new();
        Vector2 _scroll;

        [MenuItem("Strawhenge/Navigation/" + Name)]
        static void ShowWizard() => DisplayWizard<CreateNavigationLayerWizard>(Name, "Create");

        // With a navigation layer, the first choice updates it. Then come the controller's layers, by index, to
        // replace, and last a new layer.
        int ChoiceOffset => _hasNavigationLayer ? 1 : 0;

        bool Updates => _animatorController != null && _hasNavigationLayer && _layerChoice == 0;

        int ChosenLayerIndex => _layerChoice - ChoiceOffset;

        bool AddsNewLayer =>
            _animatorController == null || !Updates && ChosenLayerIndex >= _animatorController.layers.Length;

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
                    new GUIContent(
                        "Layer",
                        "Update the navigation layer in place, replace a layer's contents, or add a new layer."),
                    _layerChoice,
                    _layerChoices);

                LoadIfUpdating();

                if (AddsNewLayer)
                {
                    _newLayerName = EditorGUILayout.TextField("New Layer Name", _newLayerName);
                }
                else if (!Updates && !NavigationLayerGenerator.IsEmpty(_animatorController, ChosenLayerIndex))
                {
                    _replaceContents = EditorGUILayout.Toggle(
                        new GUIContent("Replace This Layer's Contents", "Everything in the layer is removed first."),
                        _replaceContents);
                }
            }

            _serializedWizard.Update();

            foreach (var warning in _warnings)
                EditorGUILayout.HelpBox(warning, MessageType.Warning);

            if (Updates && !_reading.CanReadLocomotion)
            {
                Field(nameof(_replaceLocomotionTree), "Replace Locomotion's Tree",
                    "Its tree can't be read (see above), so it's left as it is unless this is ticked.");
            }

            if (Updates && !_reading.CanReadStrafing)
            {
                Field(nameof(_replaceStrafingTree), "Replace Strafing's Tree",
                    "Its tree can't be read (see above), so it's left as it is unless this is ticked.");
            }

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
            Field(nameof(_strafeLegsTurnRound), "Legs Turn Round",
                "The back and back diagonal clips step backwards with the legs turned the other way from the " +
                "others' (most sets that turn the legs towards the movement do). Strafing is then split into a " +
                "forward-legs and a backward-legs tree on 'Strafe Legs', so their steps never blend for long.");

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
            if (Updates)
            {
                UpdateLayer();
                return;
            }

            var controller = _animatorController;
            int layerIndex;

            if (AddsNewLayer)
            {
                layerIndex = NavigationLayerGenerator.AddLayer(controller, _newLayerName.Trim());
            }
            else
            {
                layerIndex = ChosenLayerIndex;
                NavigationLayerGenerator.ClearLayer(controller, layerIndex);
            }

            NavigationLayerGenerator.BuildLayer(controller, layerIndex, CreateArgs());

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = controller;
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);
        }

        // Not Update: an EditorWindow's Update is called every frame.
        void UpdateLayer()
        {
            var controller = _animatorController;

            var notes = NavigationLayerUpdater.Update(
                controller,
                CreateArgs(),
                rebuildLocomotion: _reading.CanReadLocomotion || _replaceLocomotionTree,
                rebuildStrafing: _reading.CanReadStrafing || _replaceStrafingTree);

            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = controller;
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);

            if (notes.Count > 0)
                EditorUtility.DisplayDialog(Name, string.Join("\n\n", notes), "OK");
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
            MirrorStrafeLeft = _mirrorStrafeLeft,
            StrafeLegsTurnRound = _strafeLegsTurnRound
        };

        // Loads the fields from the navigation layer when the update is first chosen for a controller (again after
        // choosing something else), so they start as the layer has them.
        void LoadIfUpdating()
        {
            if (!Updates)
            {
                _readFrom = null;
                return;
            }

            if (_readFrom == _animatorController && _reading != null)
                return;

            _readFrom = _animatorController;
            _reading = NavigationLayerReader.Read(NavigationAnimatorLayout.Find(_animatorController));
            _replaceLocomotionTree = false;
            _replaceStrafingTree = false;

            var args = _reading.Args;
            _idle = args.Idle;
            _walk = args.Walk;
            _run = args.Run;
            _sprint = args.Sprint;
            _airborne = args.Airborne;
            _falling = args.Falling;
            _strafeUsesLocomotionClips = args.StrafeUsesLocomotionClips;
            _mirrorStrafeLeft = args.MirrorStrafeLeft;
            _strafeLegsTurnRound = args.StrafeLegsTurnRound;
            _strafeIdle = args.StrafeIdle;
            _strafeWalk = args.StrafeWalk;
            _strafeRun = args.StrafeRun;

            _serializedWizard.Update();
        }

        // The layer choices follow the controller: when it changes, the choice goes to updating its navigation layer,
        // else to replacing the base layer.
        void RefreshLayerChoices()
        {
            if (_layersReadFrom == _animatorController && _layerChoices.Length > 0)
                return;

            _layersReadFrom = _animatorController;

            if (_animatorController == null)
            {
                _layerChoices = Array.Empty<string>();
                _hasNavigationLayer = false;
                return;
            }

            var layers = _animatorController.layers;
            var layout = NavigationAnimatorLayout.Find(_animatorController);
            _hasNavigationLayer = layout.Locomotion.HasSome();

            var update = _hasNavigationLayer
                ? new[] { $"Update '{layers[layout.LayerIndex].name}' (navigation layer)" }
                : Array.Empty<string>();

            _layerChoices = update
                .Concat(layers.Select((x, i) =>
                    $"Replace '{x.name}'" + (i == 0 ? " (base layer)" : string.Empty)))
                .Append("Add New Layer")
                .ToArray();

            _layerChoice = 0;
            _replaceContents = false;
        }

        void Validate()
        {
            RefreshLayerChoices();
            LoadIfUpdating();

            helpString = Updates
                ? "Updates the navigation layer in place, as loaded below: Locomotion's and Strafing's blend trees " +
                  "are built again from these clips, keeping each child's cycle offset and time scale where its " +
                  "clip stays, and missing parameters, states and transitions are added. Pivots, jumps, landings, " +
                  "behaviours, transitions already there and the other layers are left as they are. One undo step."
                : "Builds Locomotion, Strafing, and Pivot, Landing and Jumping sub-state machines into a layer, " +
                  "and adds the parameters it needs. Add pivots, jumps and landings to it with their own tools.";
            createButtonName = Updates ? "Update" : "Create";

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

            if (Updates)
                return string.Empty;

            if (!NavigationLayerGenerator.IsEmpty(_animatorController, ChosenLayerIndex) && !_replaceContents)
                return $"Tick '{ObjectNames.NicifyVariableName(nameof(_replaceContents))}' to replace it.";

            return string.Empty;
        }

        void FindWarnings()
        {
            _warnings.Clear();

            if (_animatorController == null)
                return;

            var layers = _animatorController.layers;

            if (Updates)
                _warnings.AddRange(_reading.Problems);

            var replaces = !Updates && !AddsNewLayer;

            if (replaces && !NavigationLayerGenerator.IsEmpty(_animatorController, ChosenLayerIndex))
            {
                var root = layers[ChosenLayerIndex].stateMachine;
                var states = AnimatorControllerWalker.States(root).Count();
                var subStateMachines = AnimatorControllerWalker.StateMachines(root).Count() - 1;

                _warnings.Add(
                    $"Everything in '{layers[ChosenLayerIndex].name}' is removed first: {states} state(s) and " +
                    $"{subStateMachines} sub-state machine(s), with their transitions and blend trees, including " +
                    "any pivots, jumps and landings added to it. Unity's undo doesn't cover this reliably: commit " +
                    "the controller first. The layer's name, weight, mask and blending, and the other layers, stay.");
            }

            if (replaces)
            {
                foreach (var synced in layers.Where(x => x.syncedLayerIndex == ChosenLayerIndex))
                {
                    _warnings.Add(
                        $"Layer '{synced.name}' is synced to '{layers[ChosenLayerIndex].name}': its motion overrides " +
                        "are for the states being replaced, and are lost.");
                }
            }

            var layout = NavigationAnimatorLayout.Find(_animatorController);
            if (!Updates && layout.Locomotion.HasSome() && (AddsNewLayer || layout.LayerIndex != ChosenLayerIndex))
            {
                _warnings.Add(
                    $"Layer '{layers[layout.LayerIndex].name}' already has the navigation parts, so the controller " +
                    "would have two. Update or replace that layer instead.");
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
