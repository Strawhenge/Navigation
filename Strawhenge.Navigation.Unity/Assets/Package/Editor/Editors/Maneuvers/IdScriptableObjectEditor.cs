using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Editor.Ids;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Editors.Maneuvers
{
    // Shows a pivot, jump or landing asset's ID read-only: the setup tools set it, and Animator controllers' transitions
    // are keyed on it. Warns when another asset of the same type has the same ID, as a copy made with Ctrl+D does,
    // and can give this one a new ID.
    abstract class IdScriptableObjectEditor : UnityEditor.Editor
    {
        const string ScriptFieldName = "m_Script";

        IReadOnlyList<IdAsset> _sharingId = Array.Empty<IdAsset>();

        // "pivot", "jump" or "landing".
        protected abstract string Kind { get; }

        protected abstract string IdFieldName { get; }

        protected abstract AnimatorParameter IdParameter { get; }

        protected abstract IReadOnlyList<IdAsset> FindAllAssets();

        SerializedProperty IdProperty => serializedObject.FindProperty(IdFieldName);

        protected void OnEnable() => FindAssetsSharingId();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty(ScriptFieldName));
                EditorGUILayout.PropertyField(
                    IdProperty,
                    new GUIContent("ID", "Set by the setup tools. Animator controllers' transitions use it."));
            }

            DrawPropertiesExcluding(serializedObject, ScriptFieldName, IdFieldName);
            serializedObject.ApplyModifiedProperties();

            DrawSharedIdWarning();
        }

        void FindAssetsSharingId() =>
            _sharingId = IdDuplicates.SharingId(FindAllAssets(), target, IdProperty.intValue);

        void DrawSharedIdWarning()
        {
            if (_sharingId.Count == 0)
                return;

            var names = string.Join(", ", _sharingId.Select(x => $"'{x.Asset.name}'"));

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                $"Other {Kind}s have ID {IdProperty.intValue}: {names}. Each {Kind} needs its own ID, or the " +
                $"Animator can't tell them apart. If this {Kind} is a copy, give it a new ID.",
                MessageType.Warning);

            if (GUILayout.Button("Assign New ID"))
            {
                AssignNewId();

                // The ID just changed under this inspector: end this GUI pass rather than finish its layout.
                GUIUtility.ExitGUI();
            }
        }

        // A new ID free in every asset of this type and every Animator controller in the project, after a
        // confirmation, as one undoable step.
        void AssignNewId()
        {
            var oldId = IdProperty.intValue;

            var usedIds = FindAllAssets()
                .Select(x => x.Id)
                .Concat(ProjectAssets.AnimatorControllers().SelectMany(x => ParameterIdHelper.UsedIds(x, IdParameter)));

            var newId = ParameterIdHelper.NextIds(usedIds)[0];

            var confirmed = EditorUtility.DisplayDialog(
                "Assign New ID",
                $"Give '{target.name}' ID {newId}?\n\nAnimator controller transitions for ID {oldId} will stay " +
                $"with the other {Kind}s that have it, so do this on the copy, not on the {Kind} your controllers " +
                "already use.",
                "Assign",
                "Cancel");

            if (!confirmed)
                return;

            serializedObject.Update();
            IdProperty.intValue = newId;
            serializedObject.ApplyModifiedProperties();

            FindAssetsSharingId();
        }
    }
}
