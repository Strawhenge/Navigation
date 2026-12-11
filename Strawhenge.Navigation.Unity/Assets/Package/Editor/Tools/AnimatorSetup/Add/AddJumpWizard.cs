using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a jump wind-up to an Animator controller's navigation layer (JumpStateGenerator), entered from both
    // Locomotion and Strafing (the settings decide which jumps play while strafing), with new jump assets in
    // the selected folder (given free IDs) or existing ones (keeping theirs). A pair adds a state per planted foot,
    // the second mirrored. It can add the OnJumpLaunch event the clip needs to launch the jump.
    class AddJumpWizard : ScriptableWizard
    {
        const string Name = "Jump...";
        const float DefaultLaunchTime = 0.5f;

        [SerializeField] AnimatorController _animatorController;
        [SerializeField] AnimationClip _clip;
        [SerializeField] string _jumpName;
        [SerializeField] bool _footVariants;
        [SerializeField] bool _clipStartsOnLeftFoot;
        [SerializeField] bool _useExistingAssets;
        [SerializeField] JumpScriptableObject _jump;
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;
        [SerializeField] float _speed = 1f;
        [SerializeField] float _transitionDuration = AddJumpArgs.DefaultTransitionDuration;
        [SerializeField] float _exitTime = AddJumpArgs.DefaultExitTime;
        [SerializeField] bool _addLaunchEvent = true;
        [SerializeField] float _launchTime = DefaultLaunchTime;

        [MenuItem("Assets/Create/Strawhenge/Navigation/" + Name)]
        static void ShowWizard() => DisplayWizard<AddJumpWizard>("Add Jump", "Add");

        string TrimmedName => _jumpName == null ? string.Empty : _jumpName.Trim();

        int Count => _footVariants ? 2 : 1;

        bool ClipNeedsLaunchEvent => _clip != null && !JumpLaunchEvents.Has(_clip);

        void OnEnable()
        {
            _animatorController = LastUsed.AnimatorController;
            OnWizardUpdate();
        }

        void OnSelectionChange()
        {
            OnWizardUpdate();
            Repaint();
        }

        protected override bool DrawWizardGUI()
        {
            EditorGUI.BeginChangeCheck();

            _animatorController = (AnimatorController)EditorGUILayout.ObjectField(
                "Animator Controller", _animatorController, typeof(AnimatorController), allowSceneObjects: false);

            var clip = (AnimationClip)EditorGUILayout.ObjectField(
                "Wind-Up Clip", _clip, typeof(AnimationClip), allowSceneObjects: false);
            if (clip != _clip && clip != null && TrimmedName.Length == 0)
                _jumpName = clip.name;
            _clip = clip;

            if (ClipNeedsLaunchEvent)
            {
                EditorGUILayout.HelpBox(
                    $"'{_clip.name}' has no '{JumpLaunchEvents.FunctionName}' event, which launches the jump. " +
                    "Without one, the jump waits for the Animator wait timeout.",
                    MessageType.Warning);

                _addLaunchEvent = EditorGUILayout.Toggle(
                    new GUIContent("Add Launch Event", $"Adds '{JumpLaunchEvents.FunctionName}' to the clip (for " +
                                                       "a model's clip, in its import settings)."),
                    _addLaunchEvent);

                if (_addLaunchEvent)
                {
                    _launchTime = EditorGUILayout.Slider(
                        new GUIContent("Launch At", "Where in the clip the feet leave the ground (0 to 1)."),
                        _launchTime, 0f, 1f);
                }
            }

            _jumpName = EditorGUILayout.TextField(
                new GUIContent("Name", "The state's name, and the new jump asset's. A pair adds ' Right Planted' " +
                                       "and ' Left Planted'."),
                _jumpName);

            _footVariants = EditorGUILayout.Toggle(
                new GUIContent("One Per Planted Foot", "A state for each foot the jump can push off from, the " +
                                                       "second playing the clip mirrored, each with its own ID."),
                _footVariants);

            if (_footVariants)
            {
                _clipStartsOnLeftFoot = EditorGUILayout.Toggle(
                    new GUIContent("Clip Starts On Left Foot", "Tick if the clip pushes off with the left foot " +
                                                               "planted."),
                    _clipStartsOnLeftFoot);
            }

            _useExistingAssets = EditorGUILayout.Toggle(
                new GUIContent("Use Existing Jump Assets", "Keep their IDs, so they play the same jump in every " +
                                                           "controller. Otherwise new ones are made."),
                _useExistingAssets);

            if (_useExistingAssets)
            {
                _jump = (JumpScriptableObject)EditorGUILayout.ObjectField(
                    _footVariants ? "Right Foot Planted Jump" : "Jump",
                    _jump, typeof(JumpScriptableObject), allowSceneObjects: false);

                if (_footVariants)
                {
                    _leftFootPlantedJump = (JumpScriptableObject)EditorGUILayout.ObjectField(
                        "Left Foot Planted Jump",
                        _leftFootPlantedJump, typeof(JumpScriptableObject), allowSceneObjects: false);
                }
            }

            EditorGUILayout.Space();

            _speed = EditorGUILayout.FloatField("Speed", _speed);
            _transitionDuration = EditorGUILayout.FloatField(
                new GUIContent("Transition Duration", "Into the wind-up, and from it to the airborne state (seconds)."),
                _transitionDuration);
            _exitTime = EditorGUILayout.Slider(
                new GUIContent("Exit Time", "When the wind-up goes on to the airborne state."),
                _exitTime, 0f, 1f);

            return EditorGUI.EndChangeCheck();
        }

        void OnWizardUpdate()
        {
            var problem = FindProblem();
            errorString = problem ?? string.Empty;
            isValid = problem == null;

            helpString = isValid && !_useExistingAssets
                ? $"New jump ID{(Count > 1 ? "s" : string.Empty)}: {string.Join(" and ", NewIds())}."
                : string.Empty;
        }

        void OnWizardCreate()
        {
            var ids = _useExistingAssets ? ExistingIds() : NewIds();
            var launchEventProblem = ClipNeedsLaunchEvent && _addLaunchEvent &&
                                     JumpLaunchEvents.HasProblemAdding(_clip, _launchTime, out var problem)
                ? problem
                : null;
            var created = _useExistingAssets ? new List<Object>() : CreateAssets(ids);

            JumpStateGenerator.AddJump(_animatorController, new AddJumpArgs
            {
                Name = TrimmedName.Length > 0 ? TrimmedName : _jump.name,
                Clip = _clip,
                Id = ids[0],
                LeftFootPlantedId = _footVariants ? ids[1] : null,
                ClipStartsOnLeftFoot = _clipStartsOnLeftFoot,
                Speed = _speed,
                TransitionDuration = _transitionDuration,
                ExitTime = _exitTime
            });

            EditorUtility.SetDirty(_animatorController);
            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = _animatorController;
            if (created.Count > 0)
                Selection.objects = created.ToArray();

            var notes = new List<string>();

            if (launchEventProblem != null)
                notes.Add($"The '{JumpLaunchEvents.FunctionName}' event wasn't added: {launchEventProblem}");

            if (_footVariants)
            {
                notes.Add($"Set 'Left Foot Planted Jump' to the left-foot jump (ID {ids[1]}) on each profile that " +
                          $"plays the right-foot one (ID {ids[0]}), or the right-foot version plays for both feet.");
            }

            if (notes.Count > 0)
                EditorUtility.DisplayDialog("Jump Added", string.Join("\n\n", notes), "OK");
        }

        string FindProblem()
        {
            if (_animatorController == null)
                return "Choose an Animator controller.";

            if (_clip == null)
                return "Choose a wind-up clip.";

            if (_useExistingAssets)
            {
                if (_jump == null || (_footVariants && _leftFootPlantedJump == null))
                    return "Choose the jump assets.";

                if (_footVariants && _jump == _leftFootPlantedJump)
                    return "Choose a different jump asset for each foot.";
            }
            else
            {
                if (TrimmedName.Length == 0)
                    return "Enter a name.";

                if (TrimmedName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                    return "The name can't be used as a file name.";

                var existing = AssetPaths().FirstOrDefault(x => AssetDatabase.LoadAssetAtPath<Object>(x) != null);
                if (existing != null)
                    return $"'{existing}' already exists.";
            }

            if (_transitionDuration < 0f || _speed <= 0f)
                return "Speed must be above 0, and the transition duration not below 0.";

            return JumpStateGenerator.TryFindProblem(
                _animatorController, _useExistingAssets ? ExistingIds() : NewIds(), out var problem)
                ? problem
                : null;
        }

        // Free in every jump asset in the project and in the controller.
        int[] NewIds()
        {
            var used = ProjectAssets.Jumps()
                .Select(x => x.Id)
                .Concat(ParameterIdHelper.UsedIds(_animatorController, AnimatorParameters.JumpId));

            return ParameterIdHelper.NextIds(used, Count);
        }

        int[] ExistingIds() =>
            _footVariants ? new[] { _jump.Id, _leftFootPlantedJump.Id } : new[] { _jump.Id };

        string[] AssetPaths()
        {
            var folder = SelectionHelper.GetAssetDirectoryPath();

            return _footVariants
                ? new[]
                {
                    $"{folder}/{FootVariantNames.RightPlanted(TrimmedName)}.asset",
                    $"{folder}/{FootVariantNames.LeftPlanted(TrimmedName)}.asset"
                }
                : new[] { $"{folder}/{TrimmedName}.asset" };
        }

        List<Object> CreateAssets(int[] ids)
        {
            var paths = AssetPaths();
            var created = new List<Object>();

            for (var i = 0; i < paths.Length; i++)
            {
                created.Add(IdAssetFactory.Create<JumpScriptableObject>(
                    paths[i], ids[i], JumpScriptableObject.IdFieldName));
            }

            return created;
        }
    }
}
