using Strawhenge.Navigation.Unity.Animation.RootMotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.Locomotion.Motors.Rigidbody;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Editors
{
    // Flags a character whose motor doesn't get the Animator's root motion: an Animator with no RootMotionRelayScript
    // beside it. Shown here rather than logged, so setups that don't need it (and tests) aren't warned. Without one,
    // the Rigidbody motor can't turn during pivots. The CharacterController motor only needs one when the Animator
    // isn't on its GameObject: Unity's own root motion goes through a CharacterController beside the Animator, but
    // moves the Animator's own GameObject otherwise.
    [CustomEditor(typeof(CharacterMotorScript), editorForChildClasses: true)]
    class CharacterMotorScriptEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var motor = (CharacterMotorScript)target;
            var animator = motor.GetComponentInChildren<Animator>(includeInactive: true);
            if (animator == null || animator.GetComponent<RootMotionRelayScript>() != null)
                return;

            var message = GetMissingRelayMessage(motor, animator);
            if (message == null)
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

        // Null when it doesn't need one: a motor that doesn't take root motion, or a CharacterController motor with the
        // Animator on its GameObject.
        static string GetMissingRelayMessage(CharacterMotorScript motor, Animator animator) => motor switch
        {
            RigidbodyMotorScript =>
                "pivots won't turn this character. Characters that don't use pivots don't need one.",
            CharacterControllerMotorScript when animator.gameObject != motor.gameObject =>
                "the Animator isn't on this GameObject, so its root motion moves the Animator's GameObject rather " +
                "than the character: pivots won't move or turn it.",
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
