using UnityEditor;
using UnityEngine;

namespace Development.Editor
{
    // Play-mode buttons for DevelopmentActionScript's actions, and what a held action is holding.
    [CustomEditor(typeof(DevelopmentActionScript))]
    public class DevelopmentActionScriptEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var actions = (DevelopmentActionScript)target;

            EditorGUILayout.Separator();
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            EditorGUI.BeginDisabledGroup(!Application.isPlaying);

            EditorGUI.BeginDisabledGroup(actions.Current != null);

            if (GUILayout.Button("Backflip (held, no gravity)"))
                actions.Backflip();

            if (GUILayout.Button("Dodge (held)"))
                actions.Dodge();

            if (GUILayout.Button("Kick (held)"))
                actions.Kick();

            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("Wave (upper body)"))
                actions.Wave();

            var isCarrying = Application.isPlaying && actions.IsCarrying;
            if (GUILayout.Button(isCarrying ? "Stop Carrying (upper body)" : "Carry (upper body)"))
                actions.SetCarrying(!isCarrying);

            EditorGUI.EndDisabledGroup();

            if (!Application.isPlaying)
                return;

            EditorGUILayout.Separator();
            EditorGUILayout.HelpBox(
                actions.Current == null
                    ? "No held action playing."
                    : $"Playing '{actions.Current}'. Holding Locomotion: {actions.IsHoldingLocomotion}. " +
                      $"Pausing Destination: {actions.IsPausingDestination}.",
                MessageType.None);
        }

        // Keeps the state up to date.
        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
