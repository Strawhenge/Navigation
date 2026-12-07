using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Flags a character whose motor doesn't get the Animator's root motion: an Animator with no RootMotionRelayScript
    // beside it. Shown here rather than logged, so setups that don't need it (and tests) aren't warned. Without one,
    // the Rigidbody motor can't turn during pivots, and the CharacterController motor's height isn't left to gravity
    // while locomotion is held.
    [CustomEditor(typeof(CharacterMotorScript), editorForChildClasses: true)]
    public class CharacterMotorScriptEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var motor = (CharacterMotorScript)target;
            var message = GetMissingRelayMessage(motor);

            if (message == null)
                return;

            var animator = motor.GetComponentInChildren<Animator>(includeInactive: true);
            if (animator == null || animator.GetComponent<RootMotionRelayScript>() != null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                $"No {nameof(RootMotionRelayScript)} on the Animator's GameObject ('{animator.name}'): {message}",
                MessageType.Warning);

            if (GUILayout.Button($"Add {ObjectNames.NicifyVariableName(nameof(RootMotionRelayScript))}"))
            {
                AddRelay(animator.gameObject, motor);

                // The components just changed under this inspector: end this GUI pass rather than finish its layout.
                GUIUtility.ExitGUI();
            }
        }

        // Null for a motor that doesn't take root motion.
        static string GetMissingRelayMessage(CharacterMotorScript motor) => motor switch
        {
            RigidbodyMotorScript =>
                "pivots won't turn this character. Characters that don't use pivots don't need one.",
            CharacterControllerMotorScript =>
                "while locomotion is held with gravity, root motion moves this character up and down with its clip " +
                "rather than leaving its height to gravity. Characters that are never held don't need one.",
            _ => null
        };

        // Adds the relay with its motor set, as one undoable step.
        static void AddRelay(GameObject animatorObject, CharacterMotorScript motor)
        {
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName($"Add {nameof(RootMotionRelayScript)}");

            var relay = Undo.AddComponent<RootMotionRelayScript>(animatorObject);

            var serializedRelay = new SerializedObject(relay);
            serializedRelay.FindProperty(RootMotionRelayScript.MotorFieldName).objectReferenceValue = motor;
            serializedRelay.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
        }
    }
}
