using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Ids;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // Adds a landing to an Animator controller's navigation layer (LandingStateGenerator), with a new landing asset
    // in the selected folder (given a free ID) or an existing one (keeping its ID).
    class AddLandingWizard : ScriptableWizard
    {
        const string Name = "Landing...";

        [SerializeField] AnimatorController _animatorController;
        [SerializeField] AnimationClip _clip;
        [SerializeField] string _landingName;
        [SerializeField] bool _useExistingAsset;
        [SerializeField] LandingScriptableObject _landing;
        [SerializeField] float _speed = 1f;
        [SerializeField] float _transitionDuration = AddLandingArgs.DefaultTransitionDuration;
        [SerializeField] float _exitTime = AddLandingArgs.DefaultExitTime;

        [MenuItem("Assets/Create/Strawhenge/Navigation/" + Name)]
        static void ShowWizard() => DisplayWizard<AddLandingWizard>("Add Landing", "Add");

        string TrimmedName => _landingName == null ? string.Empty : _landingName.Trim();

        string AssetPath => $"{SelectionHelper.GetAssetDirectoryPath()}/{TrimmedName}.asset";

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
                _landingName = clip.name;
            _clip = clip;

            _landingName = EditorGUILayout.TextField(
                new GUIContent("Name", "The state's name, and the new landing asset's."),
                _landingName);

            _useExistingAsset = EditorGUILayout.Toggle(
                new GUIContent("Use Existing Landing Asset", "Keep its ID, so it plays the same landing in every " +
                                                             "controller. Otherwise a new one is made."),
                _useExistingAsset);

            if (_useExistingAsset)
            {
                _landing = (LandingScriptableObject)EditorGUILayout.ObjectField(
                    "Landing", _landing, typeof(LandingScriptableObject), allowSceneObjects: false);
            }

            EditorGUILayout.Space();

            _speed = EditorGUILayout.FloatField("Speed", _speed);
            _transitionDuration = EditorGUILayout.FloatField(
                new GUIContent("Transition Duration", "Into the landing, and out of it as its clip ends (seconds)."),
                _transitionDuration);
            _exitTime = EditorGUILayout.Slider(
                new GUIContent("Exit Time", "When the landing leaves as its clip ends."),
                _exitTime, 0f, 1f);

            return EditorGUI.EndChangeCheck();
        }

        void OnWizardUpdate()
        {
            var problem = FindProblem();
            errorString = problem ?? string.Empty;
            isValid = problem == null;

            helpString = isValid && !_useExistingAsset ? $"New landing ID: {NewId()}." : string.Empty;
        }

        void OnWizardCreate()
        {
            var id = _useExistingAsset ? _landing.Id : NewId();
            var created = _useExistingAsset
                ? null
                : IdAssetFactory.Create<LandingScriptableObject>(AssetPath, id, LandingScriptableObject.IdFieldName);

            LandingStateGenerator.AddLanding(_animatorController, new AddLandingArgs
            {
                Name = TrimmedName.Length > 0 ? TrimmedName : _landing.name,
                Clip = _clip,
                Id = id,
                Speed = _speed,
                TransitionDuration = _transitionDuration,
                ExitTime = _exitTime
            });

            EditorUtility.SetDirty(_animatorController);
            AssetDatabase.SaveAssets();

            LastUsed.AnimatorController = _animatorController;
            if (created != null)
                Selection.activeObject = created;
        }

        string FindProblem()
        {
            if (_animatorController == null)
                return "Choose an Animator controller.";

            if (_clip == null)
                return "Choose a clip.";

            if (_useExistingAsset)
            {
                if (_landing == null)
                    return "Choose the landing asset.";
            }
            else
            {
                if (TrimmedName.Length == 0)
                    return "Enter a name.";

                if (TrimmedName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                    return "The name can't be used as a file name.";

                if (AssetDatabase.LoadAssetAtPath<Object>(AssetPath) != null)
                    return $"'{AssetPath}' already exists.";
            }

            if (_transitionDuration < 0f || _speed <= 0f)
                return "Speed must be above 0, and the transition duration not below 0.";

            return LandingStateGenerator.TryFindProblem(
                _animatorController, _useExistingAsset ? _landing.Id : NewId(), out var problem)
                ? problem
                : null;
        }

        // Free in every landing asset in the project and in the controller.
        int NewId()
        {
            var used = ProjectAssets.Landings()
                .Select(x => x.Id)
                .Concat(ParameterIdHelper.UsedIds(_animatorController, AnimatorParameters.LandingId));

            return ParameterIdHelper.NextIds(used)[0];
        }
    }
}
