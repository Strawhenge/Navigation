using UnityEditor;
using UnityEngine;

namespace Development.Editor
{
    // Play-mode buttons for DevelopmentActionScript: each held action, each upper body action, and carrying on and
    // off. Shows the action playing and what it holds.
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

            var heldActions = actions.HeldActions;
            if (heldActions != null)
            {
                EditorGUI.BeginDisabledGroup(actions.Current != null);

                for (var i = 0; i < heldActions.Length; i++)
                {
                    if (GUILayout.Button($"{heldActions[i].Name} (held{(heldActions[i].UseGravity ? "" : ", no gravity")})"))
                        actions.PerformHeldAction(i);
                }

                EditorGUI.EndDisabledGroup();
            }

            var upperBodyTriggers = actions.UpperBodyTriggers;
            if (upperBodyTriggers != null)
            {
                for (var i = 0; i < upperBodyTriggers.Length; i++)
                {
                    if (GUILayout.Button($"{upperBodyTriggers[i]} (upper body)"))
                        actions.PerformUpperBodyAction(i);
                }
            }

            var isCarrying = Application.isPlaying && actions.IsCarrying;
            if (GUILayout.Button(isCarrying ? "Stop Carrying" : "Carry"))
                actions.SetCarrying(!isCarrying);

            EditorGUI.EndDisabledGroup();

            if (!Application.isPlaying)
                return;

            EditorGUILayout.Separator();
            EditorGUILayout.HelpBox(
                actions.Current == null
                    ? "No held action playing."
                    : $"Playing '{actions.Current.Name}'. Holding Locomotion: {actions.Hold != null}. " +
                      $"Pausing Destination: {actions.Pause != null}.",
                MessageType.None);
        }

        // Keeps the state up to date.
        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
