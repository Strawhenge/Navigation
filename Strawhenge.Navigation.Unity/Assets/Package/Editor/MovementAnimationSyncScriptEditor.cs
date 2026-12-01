using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Shows what's wrong with the Animator's controller here, as nothing checks it at runtime: problems there show
    // only as pivots, landings and jump wind-ups being skipped after a timeout.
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

        RuntimeAnimatorController CurrentController()
        {
            var animator = ((MovementAnimationSyncScript)target).GetComponent<Animator>();
            return animator != null ? animator.runtimeAnimatorController : null;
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
