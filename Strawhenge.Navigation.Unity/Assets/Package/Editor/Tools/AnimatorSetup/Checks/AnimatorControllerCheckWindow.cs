using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Checks an Animator controller or override controller against what the package needs, and optionally against
    // locomotion and destination settings. Report only.
    class AnimatorControllerCheckWindow : EditorWindow
    {
        const string Title = "Check Animator Controller";

        [SerializeField] RuntimeAnimatorController _controller;
        [SerializeField] LocomotionSettingsScriptableObject _locomotionSettings;
        [SerializeField] DestinationSettingsScriptableObject _destinationSettings;

        IReadOnlyList<CheckFinding> _findings = Array.Empty<CheckFinding>();
        string _notChecked;
        Vector2 _scroll;

        [MenuItem("Strawhenge/Navigation/" + Title)]
        static void ShowWindow() => Open();

        // Opens the window on the controller it shows, else the selected controller or the last one used.
        public static void Open()
        {
            var window = GetWindow<AnimatorControllerCheckWindow>(Title);

            if (window._controller == null)
                window._controller = SelectedOrLastUsedController();

            CheckAndShow(window);
        }

        // Opens the window on the controller given.
        public static void Open(RuntimeAnimatorController controller)
        {
            var window = GetWindow<AnimatorControllerCheckWindow>(Title);
            window._controller = controller;
            CheckAndShow(window);
        }

        static void CheckAndShow(AnimatorControllerCheckWindow window)
        {
            window.Check();
            window.Show();
        }

        void OnEnable() => Check();

        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();

            _controller = (RuntimeAnimatorController)EditorGUILayout.ObjectField(
                new GUIContent("Animator Controller", "An Animator controller, or an override controller."),
                _controller,
                typeof(RuntimeAnimatorController),
                allowSceneObjects: false);

            _locomotionSettings = (LocomotionSettingsScriptableObject)EditorGUILayout.ObjectField(
                new GUIContent("Locomotion Settings (optional)", "Checks the controller can play their profiles."),
                _locomotionSettings,
                typeof(LocomotionSettingsScriptableObject),
                allowSceneObjects: false);

            _destinationSettings = (DestinationSettingsScriptableObject)EditorGUILayout.ObjectField(
                new GUIContent("Destination Settings (optional)", "Checks the controller can play their profiles."),
                _destinationSettings,
                typeof(DestinationSettingsScriptableObject),
                allowSceneObjects: false);

            if (EditorGUI.EndChangeCheck())
                Check();

            if (GUILayout.Button("Check Again"))
                Check();

            EditorGUILayout.Space();

            if (_notChecked != null)
            {
                EditorGUILayout.HelpBox(_notChecked, MessageType.Info);
                return;
            }

            CheckFindingsGui.DrawSummary(_findings);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            CheckFindingsGui.Draw(_findings);
            EditorGUILayout.EndScrollView();
        }

        void Check()
        {
            _findings = Array.Empty<CheckFinding>();

            if (_controller == null)
            {
                _notChecked = "Choose an Animator controller or override controller to check.";
                return;
            }

            if (!ResolvedAnimatorController.TryResolve(_controller, out var resolved))
            {
                _notChecked = $"'{_controller.name}' has no Animator controller underneath it to check.";
                return;
            }

            _notChecked = null;
            LastUsed.AnimatorController = resolved.Controller;

            _findings = AnimatorControllerChecker.Check(
                new AnimatorCheckArgs(resolved, ProjectIds.FromProject(), ProfileIdSets()));
        }

        IReadOnlyList<ProfileIdSet> ProfileIdSets()
        {
            var sets = new List<ProfileIdSet>();

            if (_locomotionSettings != null)
            {
                sets.Add(ProfileIdSet.From(
                    _locomotionSettings, $"Locomotion settings '{_locomotionSettings.name}'"));
            }

            if (_destinationSettings != null)
            {
                sets.Add(ProfileIdSet.From(
                    _destinationSettings, $"Destination settings '{_destinationSettings.name}'"));
            }

            return sets;
        }

        static RuntimeAnimatorController SelectedOrLastUsedController()
        {
            if (Selection.activeObject is RuntimeAnimatorController selected)
                return selected;

            AnimatorController lastUsed = LastUsed.AnimatorController;
            return lastUsed != null ? lastUsed : null;
        }
    }
}
