using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a pivot to an Animator controller's navigation layer (PivotStateGenerator), with new pivot assets in the
    // selected folder (given free IDs) or existing ones (keeping theirs, so one pivot plays the same in every
    // controller). A pair adds a state per planted foot, the second mirrored; the profiles that play it then need
    // its left-foot asset set.
    class AddPivotWizard : ScriptableWizard
    {
        const string Name = "Pivot...";

        [SerializeField] AnimatorController _animatorController;
        [SerializeField] AnimationClip _clip;
        [SerializeField] string _pivotName;
        [SerializeField] bool _footVariants;
        [SerializeField] bool _clipStartsOnLeftFoot;
        [SerializeField] bool _useExistingAssets;
        [SerializeField] PivotScriptableObject _pivot;
        [SerializeField] PivotScriptableObject _leftFootPlantedPivot;
        [SerializeField] float _speed = 1f;
        [SerializeField] float _transitionDuration = AddPivotArgs.DefaultTransitionDuration;
        [SerializeField] float _exitTime = AddPivotArgs.DefaultExitTime;
        [SerializeField] bool _setCycleOffset;
        [SerializeField, Range(0f, 1f)] float _cycleOffset;

        [MenuItem("Assets/Create/Strawhenge/Navigation/" + Name)]
        static void ShowWizard() => DisplayWizard<AddPivotWizard>("Add Pivot", "Add");

        string TrimmedName => _pivotName == null ? string.Empty : _pivotName.Trim();

        int Count => _footVariants ? 2 : 1;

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
                "Clip", _clip, typeof(AnimationClip), allowSceneObjects: false);
            if (clip != _clip && clip != null && TrimmedName.Length == 0)
                _pivotName = clip.name;
            _clip = clip;

            _pivotName = EditorGUILayout.TextField(
                new GUIContent("Name", "The state's name, and the new pivot asset's. A pair adds ' Right Planted' " +
                                       "and ' Left Planted'."),
                _pivotName);

            _footVariants = EditorGUILayout.Toggle(
                new GUIContent("One Per Planted Foot", "A state for each foot the pivot can start planted on, the " +
                                                       "second playing the clip mirrored, each with its own ID."),
                _footVariants);

            if (_footVariants)
            {
                _clipStartsOnLeftFoot = EditorGUILayout.Toggle(
                    new GUIContent("Clip Starts On Left Foot", "Pivot clips start planted on the right foot by " +
                                                               "convention; tick if this one starts on the left."),
                    _clipStartsOnLeftFoot);
            }

            _useExistingAssets = EditorGUILayout.Toggle(
                new GUIContent("Use Existing Pivot Assets", "Keep their IDs, so they play the same pivot in every " +
                                                            "controller. Otherwise new ones are made."),
                _useExistingAssets);

            if (_useExistingAssets)
            {
                _pivot = (PivotScriptableObject)EditorGUILayout.ObjectField(
                    _footVariants ? "Right Foot Planted Pivot" : "Pivot",
                    _pivot, typeof(PivotScriptableObject), allowSceneObjects: false);

                if (_footVariants)
                {
                    _leftFootPlantedPivot = (PivotScriptableObject)EditorGUILayout.ObjectField(
                        "Left Foot Planted Pivot",
                        _leftFootPlantedPivot, typeof(PivotScriptableObject), allowSceneObjects: false);
                }
            }

            EditorGUILayout.Space();

            _speed = EditorGUILayout.FloatField("Speed", _speed);
            _transitionDuration = EditorGUILayout.FloatField(
                new GUIContent("Transition Duration", "Into the pivot, and out of it (seconds)."),
                _transitionDuration);
            _exitTime = EditorGUILayout.Slider(
                new GUIContent("Exit Time", "When the pivot leaves for Locomotion as its clip ends."),
                _exitTime, 0f, 1f);

            _setCycleOffset = EditorGUILayout.Toggle(
                new GUIContent("Set Cycle Offset", "For a moving pivot: where Locomotion's walk and run cycle " +
                                                   "picks up after it, so the legs carry on."),
                _setCycleOffset);

            if (_setCycleOffset)
            {
                _cycleOffset = EditorGUILayout.Slider(
                    new GUIContent("Cycle Offset", "Where the legs are in the cycle as the clip (unmirrored) ends. " +
                                                   "The mirrored version's is 0.5 further on."),
                    _cycleOffset, 0f, 1f);
            }

            return EditorGUI.EndChangeCheck();
        }

        void OnWizardUpdate()
        {
            var problem = FindProblem();
            errorString = problem ?? string.Empty;
            isValid = problem == null;

            helpString = isValid && !_useExistingAssets
                ? $"New pivot ID{(Count > 1 ? "s" : string.Empty)}: {string.Join(" and ", NewIds())}."
                : string.Empty;
        }

        void OnWizardCreate()
        {
            var ids = _useExistingAssets ? ExistingIds() : NewIds();
            var created = _useExistingAssets ? new List<Object>() : CreateAssets(ids);

            PivotStateGenerator.AddPivot(_animatorController, new AddPivotArgs
            {
                Name = TrimmedName.Length > 0 ? TrimmedName : _pivot.name,
                Clip = _clip,
                Id = ids[0],
                LeftFootPlantedId = _footVariants ? ids[1] : null,
                ClipStartsOnLeftFoot = _clipStartsOnLeftFoot,
                Speed = _speed,
                TransitionDuration = _transitionDuration,
                ExitTime = _exitTime,
                CycleOffset = _setCycleOffset ? _cycleOffset : null
            });

            EditorUtility.SetDirty(_animatorController);
            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = _animatorController;
            if (created.Count > 0)
                Selection.objects = created.ToArray();

            if (_footVariants)
            {
                EditorUtility.DisplayDialog(
                    "Pivot Added",
                    $"Set 'Left Foot Planted Pivot' to the left-foot pivot (ID {ids[1]}) on each profile that plays " +
                    $"the right-foot one (ID {ids[0]}), or the right-foot version plays for both feet.",
                    "OK");
            }
        }

        string FindProblem()
        {
            if (_animatorController == null)
                return "Choose an Animator controller.";

            if (_clip == null)
                return "Choose a clip.";

            if (_useExistingAssets)
            {
                if (_pivot == null || (_footVariants && _leftFootPlantedPivot == null))
                    return "Choose the pivot assets.";

                if (_footVariants && _pivot == _leftFootPlantedPivot)
                    return "Choose a different pivot asset for each foot.";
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

            return PivotStateGenerator.TryFindProblem(
                _animatorController, _useExistingAssets ? ExistingIds() : NewIds(), out var problem)
                ? problem
                : null;
        }

        // Free in every pivot asset in the project and in the controller.
        int[] NewIds()
        {
            var used = ProjectAssets.Pivots()
                .Select(x => x.Id)
                .Concat(ParameterIdHelper.UsedIds(_animatorController, AnimatorParameters.PivotId));

            return ParameterIdHelper.NextIds(used, Count);
        }

        int[] ExistingIds() =>
            _footVariants ? new[] { _pivot.Id, _leftFootPlantedPivot.Id } : new[] { _pivot.Id };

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
                created.Add(IdAssetFactory.Create<PivotScriptableObject>(
                    paths[i], ids[i], PivotScriptableObject.IdFieldName));
            }

            return created;
        }
    }
}
