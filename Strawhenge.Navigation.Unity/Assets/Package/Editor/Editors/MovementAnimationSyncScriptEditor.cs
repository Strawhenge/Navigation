using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Editors
{
    // Shows what's wrong with the Animator's controller here, as nothing checks it at runtime: problems there show
    // only as pivots, landings and jump wind-ups being skipped after a timeout. Also where its clips settings come
    // from: in play mode the ones in use, in edit mode whether the open scenes' resolver has them.
    [CustomEditor(typeof(MovementAnimationSyncScript))]
    class MovementAnimationSyncScriptEditor : UnityEditor.Editor
    {
        IReadOnlyList<CheckFinding> _findings = Array.Empty<CheckFinding>();
        RuntimeAnimatorController _checkedController;

        void OnEnable() => Check();

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var controller = CurrentController();
            if (controller != _checkedController)
                Check();

            DrawClipsSettings(controller);

            if (controller == null)
                return;

            var problems = _findings.Where(x => x.Severity != CheckSeverity.Info).ToArray();
            if (problems.Length == 0)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Animator Controller '{controller.name}'", EditorStyles.boldLabel);
            CheckFindingsGui.Draw(problems);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Check Again"))
                Check();

            if (GUILayout.Button("Open Checker"))
                AnimatorControllerCheckWindow.Open(controller);

            EditorGUILayout.EndHorizontal();
        }

        void DrawClipsSettings(RuntimeAnimatorController controller)
        {
            if (Application.isPlaying)
            {
                if (!((MovementAnimationSyncScript)target).ClipsSettings.HasSome(out var settings))
                    return;

                EditorGUILayout.Space();
                EditorGUILayout.HelpBox($"Clips settings: {Describe(settings)}.", MessageType.None);
                return;
            }

            if (controller == null)
                return;

            var resolver = FindObjectOfType<AnimationClipsSettingsResolverScript>();
            if (resolver == null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(
                    $"No {nameof(AnimationClipsSettingsResolverScript)} in the open scenes. Unless one is loaded " +
                    "with this character or before it, the default clips settings are used.",
                    MessageType.Info);
                return;
            }

            if (resolver.HasEntryFor(controller))
                return;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                $"'{resolver.name}' has no clips settings for '{controller.name}'. Unless they're registered at " +
                "runtime, the default clips settings are used.",
                MessageType.Warning);
        }

        static string Describe(IAnimationClipsSettings settings)
        {
            if (settings is UnityEngine.Object asset)
                return $"'{asset.name}'";

            return ReferenceEquals(settings, DefaultAnimationClipsSettings.Instance)
                ? "the defaults (none found for the controller)"
                : "set in code";
        }

        RuntimeAnimatorController CurrentController()
        {
            return ((MovementAnimationSyncScript)target).ConfiguredAnimator.HasSome(out var animator)
                ? animator.runtimeAnimatorController
                : null;
        }

        void Check()
        {
            _checkedController = CurrentController();

            _findings = _checkedController != null &&
                        ResolvedAnimatorController.TryResolve(_checkedController, out var resolved)
                ? AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved, ProjectIds.FromProject()))
                : Array.Empty<CheckFinding>();
        }
    }
}
