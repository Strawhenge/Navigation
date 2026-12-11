using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.RootMotion;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.Locomotion.Motors.Rigidbody;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.MovementSource.Destination;
using Strawhenge.Navigation.Unity.MovementSource.Locomotion;
using Strawhenge.Navigation.Unity.Restrictions;
using Strawhenge.Navigation.Unity.Warp;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor.Tools.CharacterSetup
{
    // Sets up a character from its root GameObject, the one that moves. For Locomotion, the motor (with its
    // CharacterController, or Rigidbody and CapsuleCollider) and, for Destination, the NavMeshAgent and
    // NavMeshObstacle go on the root, as they move it or move with it. The package's other scripts go on a child
    // (ChildName), so the root stays small, with Locomotion's and Destination's each on a child of that, so they're
    // easy to find, and a RootMotionRelayScript on the Animator's GameObject where the motor needs one. Every
    // reference between them is set, so no script has to look for one, and the logger, if given, on every script
    // with a logger field.
    //
    // It can be run again: a component already on the character (on the root, the child, or anywhere below, as in
    // characters set up before the child existed) is kept and wired, and only what's missing is added. References
    // and settings already set are left as they are, and reported.
    sealed class CharacterSetupGenerator
    {
        internal const string UndoName = "Set Up Navigation Character";

        readonly GameObject _root;
        readonly CharacterSetupArgs _args;
        readonly bool _apply;
        readonly CharacterSetupResult _result = new();

        // The children found or created, by path from the root, when something first goes on them; null in a preview
        // that would create them.
        readonly Dictionary<string, GameObject> _children = new();

        CharacterSetupGenerator(GameObject root, CharacterSetupArgs args, bool apply)
        {
            _root = root;
            _args = args;
            _apply = apply;
        }

        // What Generate would add and keep, changing nothing.
        internal static CharacterSetupResult Preview(GameObject root, CharacterSetupArgs args) =>
            new CharacterSetupGenerator(root, args, apply: false).Run();

        // As one undoable step.
        internal static CharacterSetupResult Generate(GameObject root, CharacterSetupArgs args)
        {
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);

            var result = new CharacterSetupGenerator(root, args, apply: true).Run();

            Undo.CollapseUndoOperations(undoGroup);
            return result;
        }

        CharacterSetupResult Run()
        {
            // Only Locomotion uses it; Destination moves the character through the NavMeshAgent.
            var motor = _args.Locomotion ? EnsureMotor() : null;

            NavMeshAgent agent = null;
            NavMeshObstacle obstacle = null;

            if (_args.Destination)
            {
                agent = Ensure<NavMeshAgent>(_root, SetUpAgent);

                if (_args.Obstacle)
                    obstacle = Ensure<NavMeshObstacle>(_root, SetUpObstacle);
            }

            var locomotion = _args.Locomotion
                ? EnsureOnCharacter<LocomotionScript>(CharacterSetupArgs.LocomotionChildName)
                : null;

            var destination = _args.Destination
                ? EnsureOnCharacter<DestinationScript>(CharacterSetupArgs.DestinationChildName)
                : null;

            // With Destination it switches between the two; with restrictions it turns Locomotion off while they
            // disable the character.
            var toggle = _args.Locomotion && (_args.Destination || _args.Restrictions)
                ? EnsureOnCharacter<LocomotionToggleScript>(CharacterSetupArgs.LocomotionChildName)
                : null;

            var facing = _args.Facing ? EnsureOnCharacter<FacingScript>() : null;
            var warp = _args.Warp ? EnsureOnCharacter<WarpScript>() : null;
            var restrictions = _args.Restrictions ? EnsureOnCharacter<MovementRestrictionsScript>() : null;

            Set(locomotion, LocomotionScript.MotorFieldName, motor);
            _args.LocomotionSettings.Do(settings =>
                SetAsset(locomotion, LocomotionScript.SettingsFieldName, settings));

            Set(destination, DestinationScript.NavMeshAgentFieldName, agent);
            Set(destination, DestinationScript.NavMeshObstacleFieldName, obstacle);
            _args.AgentModes.Do(modes => Set(destination, DestinationScript.ModesFieldName, modes));
            _args.DestinationSettings.Do(settings =>
                SetAsset(destination, DestinationScript.SettingsFieldName, settings));

            Set(toggle, LocomotionToggleScript.LocomotionFieldName, locomotion);
            Set(toggle, LocomotionToggleScript.DestinationFieldName, destination);
            Set(toggle, LocomotionToggleScript.RestrictionsFieldName, restrictions);

            Set(facing, FacingScript.LocomotionFieldName, locomotion);
            Set(facing, FacingScript.DestinationFieldName, destination);

            Set(warp, WarpScript.CharacterFieldName, _root.transform);
            Set(warp, WarpScript.LocomotionFieldName, locomotion);
            Set(warp, WarpScript.DestinationFieldName, destination);

            Set(restrictions, MovementRestrictionsScript.LocomotionFieldName, locomotion);
            Set(restrictions, MovementRestrictionsScript.DestinationFieldName, destination);
            _args.Animator.Do(animator => Set(restrictions, MovementRestrictionsScript.AnimatorFieldName, animator));

            _args.Logger.Do(logger =>
            {
                Set(locomotion, LocomotionScript.LoggerFieldName, logger);
                Set(destination, DestinationScript.LoggerFieldName, logger);
                Set(toggle, LocomotionToggleScript.LoggerFieldName, logger);
                Set(facing, FacingScript.LoggerFieldName, logger);
                Set(restrictions, MovementRestrictionsScript.LoggerFieldName, logger);
            });

            _args.Animator.Do(animator => SetUpAnimation(motor, locomotion, destination, animator));

            return _result;
        }

        // A character has one motor: one already on the root is kept, whichever it is.
        CharacterMotorScript EnsureMotor()
        {
            if (_root.TryGetComponent(out CharacterMotorScript existing))
            {
                _result.Keep(Describe(existing));

                var wanted = _args.Motor == CharacterSetupMotor.Rigidbody
                    ? typeof(RigidbodyMotorScript)
                    : typeof(CharacterControllerMotorScript);

                if (existing.GetType() != wanted)
                    _result.Note($"Kept its {existing.GetType().Name} rather than adding a {wanted.Name}.");

                return existing;
            }

            // Their RequireComponents would add these anyway; added first so they're reported.
            if (_args.Motor == CharacterSetupMotor.Rigidbody)
            {
                Ensure<Rigidbody>(_root);
                Ensure<CapsuleCollider>(_root);
                return Ensure<RigidbodyMotorScript>(_root);
            }

            Ensure<CharacterController>(_root);
            return Ensure<CharacterControllerMotorScript>(_root);
        }

        // A movement source for each of Locomotion and Destination chosen. Destination's goes first: while a trip is
        // on, it's the one moving the character.
        void SetUpAnimation(
            CharacterMotorScript motor,
            LocomotionScript locomotion,
            DestinationScript destination,
            Animator animator)
        {
            var destinationSource = _args.Destination
                ? EnsureOnCharacter<DestinationMovementSourceScript>(CharacterSetupArgs.DestinationChildName)
                : null;

            var locomotionSource = _args.Locomotion
                ? EnsureOnCharacter<LocomotionMovementSourceScript>(CharacterSetupArgs.LocomotionChildName)
                : null;

            var manager = EnsureOnCharacter<MovementSourceManagerScript>();
            var sync = EnsureOnCharacter<MovementAnimationSyncScript>();

            Set(destinationSource, DestinationMovementSourceScript.DestinationFieldName, destination);
            Set(locomotionSource, LocomotionMovementSourceScript.LocomotionFieldName, locomotion);
            SetMovementSources(manager, destinationSource, locomotionSource);

            Set(sync, MovementAnimationSyncScript.AnimatorFieldName, animator);
            Set(sync, MovementAnimationSyncScript.MovementSourceManagerFieldName, manager);

            _args.Logger.Do(logger =>
            {
                Set(destinationSource, DestinationMovementSourceScript.LoggerFieldName, logger);
                Set(locomotionSource, LocomotionMovementSourceScript.LoggerFieldName, logger);
                Set(sync, MovementAnimationSyncScript.LoggerFieldName, logger);
            });

            if (!NeedsRelay(motor, animator))
                return;

            var relay = Ensure<RootMotionRelayScript>(animator.gameObject);
            Set(relay, RootMotionRelayScript.MotorFieldName, motor);
        }

        // The motor takes root motion through the relay. The Rigidbody motor needs it for pivots (a choice, as
        // characters without pivots don't). The CharacterController motor needs it only when the Animator isn't on its
        // GameObject: Unity's own root motion goes through a CharacterController beside the Animator, but moves the
        // Animator's own GameObject otherwise. In a preview the motor may not be there yet: the one chosen is used.
        bool NeedsRelay(CharacterMotorScript motor, Animator animator)
        {
            if (!_args.Locomotion)
                return false;

            var isCharacterController = motor != null
                ? motor is CharacterControllerMotorScript
                : _args.Motor == CharacterSetupMotor.CharacterController;

            return isCharacterController
                ? animator.gameObject != _root
                : _args.RootMotionRelay;
        }

        // Stays off while the character isn't on a trip: Destination turns it on for one.
        void SetUpAgent(NavMeshAgent agent)
        {
            if (TryGetCapsule(out var radius, out var height, out var center))
            {
                agent.radius = radius;
                agent.height = height;

                // Puts the capsule's bottom on the NavMesh.
                agent.baseOffset = height / 2f - center.y;
            }

            agent.enabled = false;
        }

        // Carving stays off: a hole under the character would break its next trip's start.
        void SetUpObstacle(NavMeshObstacle obstacle)
        {
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.carving = false;

            if (TryGetCapsule(out var radius, out var height, out var center))
            {
                obstacle.radius = radius;
                obstacle.height = height;
                obstacle.center = center;
            }
        }

        // The motor's collider: the CharacterController, or the Rigidbody motor's CapsuleCollider.
        bool TryGetCapsule(out float radius, out float height, out Vector3 center)
        {
            if (_root.TryGetComponent(out CharacterController characterController))
            {
                radius = characterController.radius;
                height = characterController.height;
                center = characterController.center;
                return true;
            }

            if (_root.TryGetComponent(out CapsuleCollider capsule))
            {
                radius = capsule.radius;
                height = capsule.height;
                center = capsule.center;
                return true;
            }

            radius = 0;
            height = 0;
            center = default;
            return false;
        }

        // On the given GameObject; one already there is kept.
        T Ensure<T>(GameObject target, Action<T> setUp = null) where T : Component
        {
            if (target.TryGetComponent(out T existing))
            {
                _result.Keep(Describe(existing));
                return existing;
            }

            return Add(target, target.name, setUp);
        }

        // One anywhere on the character is kept (characters set up before the child existed have them on the root or
        // the Animator's GameObject); else it's added to the child, or to the child of it named by group.
        T EnsureOnCharacter<T>(string group = null) where T : Component
        {
            var existing = _root.GetComponentInChildren<T>(includeInactive: true);
            if (existing != null)
            {
                _result.Keep(Describe(existing));
                return existing;
            }

            return Add<T>(ResolveChild(group), group ?? _args.ChildName);
        }

        // Null in a preview. One that's set up is registered with Undo once it is, so undoing just removes it and
        // redoing brings it back set up: a NavMeshAgent recorded as on, then turned off, would be on again for a
        // moment while undoing, beside the NavMeshObstacle, which Unity warns about.
        T Add<T>(GameObject target, string targetName, Action<T> setUp = null) where T : Component
        {
            _result.Add($"{typeof(T).Name} on '{targetName}'");

            if (!_apply)
                return null;

            if (setUp == null)
                return Undo.AddComponent<T>(target);

            var added = target.AddComponent<T>();
            setUp(added);
            Undo.RegisterCreatedObjectUndo(added, UndoName);
            return added;
        }

        // The child of the root (ChildName), or the child of that named by group: one already there is used, else
        // it's made when something first goes on it.
        GameObject ResolveChild(string group)
        {
            var child = Resolve(_root, _root.name, _args.ChildName);

            return group == null
                ? child
                : Resolve(child, _args.ChildName, group);
        }

        // Null in a preview that would make it (its parent may not be there yet either).
        GameObject Resolve(GameObject parent, string parentName, string name)
        {
            var path = parentName + "/" + name;
            if (_children.TryGetValue(path, out var resolved))
                return resolved;

            var existing = parent != null ? parent.transform.Find(name) : null;
            if (existing != null)
                return _children[path] = existing.gameObject;

            _result.Add($"'{name}', a child of '{parentName}'");
            return _children[path] = _apply ? CreateChild(parent, name) : null;
        }

        // Made in the root's scene (a prefab's, in Prefab Mode), never the active one, and registered with Undo by
        // ObjectFactory. Parented through Undo too: parented behind its back, undoing finds the parent's children
        // changed, which Unity reports as an error. Then aligned with its parent, on the root's layer.
        GameObject CreateChild(GameObject parent, string name)
        {
            var child = ObjectFactory.CreateGameObject(_root.scene, HideFlags.None, name);
            Undo.SetTransformParent(child.transform, parent.transform, UndoName);

            var childTransform = child.transform;
            childTransform.localPosition = Vector3.zero;
            childTransform.localRotation = Quaternion.identity;
            childTransform.localScale = Vector3.one;
            child.layer = _root.layer;
            return child;
        }

        // Left as it is when already set to something else.
        void Set(Component target, string fieldName, Object value)
        {
            if (!_apply || target == null || value == null)
                return;

            var serializedTarget = new SerializedObject(target);
            var property = serializedTarget.FindProperty(fieldName);

            if (property.objectReferenceValue == value)
                return;

            if (property.objectReferenceValue != null)
            {
                _result.Note(
                    $"{Describe(target)}: {ObjectNames.NicifyVariableName(fieldName)} " +
                    $"('{property.objectReferenceValue.name}').");
                return;
            }

            property.objectReferenceValue = value;
            serializedTarget.ApplyModifiedProperties();
        }

        // A SerializedSource<,,> settings field, set to the asset only while it's set to nothing.
        void SetAsset(Component target, string fieldName, ScriptableObject asset)
        {
            if (!_apply || target == null || asset == null)
                return;

            var serializedTarget = new SerializedObject(target);
            var source = serializedTarget.FindProperty(fieldName);
            var type = source.FindPropertyRelative(SerializedSourceInternals.TypeFieldName);
            var scriptableObject = source.FindPropertyRelative(SerializedSourceInternals.ScriptableObjectFieldName);

            if (type.intValue == SerializedSourceInternals.ScriptableObjectTypeValue &&
                scriptableObject.objectReferenceValue == asset)
                return;

            if (type.intValue != SerializedSourceInternals.NoneTypeValue)
            {
                _result.Note($"{Describe(target)}: {ObjectNames.NicifyVariableName(fieldName)}.");
                return;
            }

            type.intValue = SerializedSourceInternals.ScriptableObjectTypeValue;
            scriptableObject.objectReferenceValue = asset;
            serializedTarget.ApplyModifiedProperties();
        }

        // Left as they are when the manager already has some.
        void SetMovementSources(MovementSourceManagerScript manager, params MovementSourceScript[] sources)
        {
            if (!_apply || manager == null)
                return;

            var wanted = sources.Where(x => x != null).ToArray();
            var serializedManager = new SerializedObject(manager);
            var array = serializedManager.FindProperty(MovementSourceManagerScript.MovementSourceScriptsFieldName);

            if (array.arraySize > 0)
            {
                var current = Enumerable.Range(0, array.arraySize)
                    .Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue);

                if (!current.SequenceEqual(wanted))
                    _result.Note($"{Describe(manager)}: its movement sources.");

                return;
            }

            array.arraySize = wanted.Length;

            for (var i = 0; i < wanted.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = wanted[i];

            serializedManager.ApplyModifiedProperties();
        }

        static string Describe(Component component) => $"{component.GetType().Name} on '{component.gameObject.name}'";
    }
}
