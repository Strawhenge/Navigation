using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Draws the Animator controller checker's findings, each with a button to select what it's about.
    static class CheckFindingsGui
    {
        public static void DrawSummary(IReadOnlyList<CheckFinding> findings)
        {
            var errors = findings.Count(x => x.Severity == CheckSeverity.Error);
            var warnings = findings.Count(x => x.Severity == CheckSeverity.Warning);
            var hints = findings.Count(x => x.Severity == CheckSeverity.Info);

            var summary = findings.Count == 0
                ? "No problems found."
                : $"{Count(errors, "error")}, {Count(warnings, "warning")}, {Count(hints, "hint")}.";

            EditorGUILayout.LabelField(summary, EditorStyles.boldLabel);
        }

        public static void Draw(IEnumerable<CheckFinding> findings)
        {
            foreach (var finding in findings)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.HelpBox(finding.Message, MessageTypeOf(finding.Severity));

                using (new EditorGUI.DisabledScope(finding.Context == null))
                {
                    if (GUILayout.Button("Select", GUILayout.Width(60)))
                    {
                        Selection.activeObject = finding.Context;
                        EditorGUIUtility.PingObject(finding.Context);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        static MessageType MessageTypeOf(CheckSeverity severity) => severity switch
        {
            CheckSeverity.Error => MessageType.Error,
            CheckSeverity.Warning => MessageType.Warning,
            _ => MessageType.Info
        };

        static string Count(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
    }
}
