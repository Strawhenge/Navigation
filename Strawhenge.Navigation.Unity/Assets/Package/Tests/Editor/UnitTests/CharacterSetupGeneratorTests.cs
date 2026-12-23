using FunctionalUtilities;
using NUnit.Framework;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.RootMotion;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Editor.Tools.CharacterSetup;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.Locomotion.Motors.Rigidbody;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.MovementSource.Destination;
using Strawhenge.Navigation.Unity.MovementSource.Locomotion;
using Strawhenge.Navigation.Unity.Restrictions;
using Strawhenge.Navigation.Unity.Warp;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The character setup tool puts the motor, NavMeshAgent and NavMeshObstacle on the character's root and the
    // package's other scripts on a child (Locomotion's and Destination's on children of it), with every reference
    // between them set, adding only what's missing.
    //
    // Each test builds its character in a preview scene (as Prefab Mode uses: not in the Hierarchy, and needing no
    // scene saved), closed afterwards, so nothing is left in the open scene.
    public class CharacterSetupGeneratorTests
    {
        const string ChildName = CharacterSetupArgs.DefaultChildName;

        readonly List<Object> _created = new();

        Scene _scene;
        GameObject _root;
        Animator _animator;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();

            _root = Track(new GameObject("Character"));

            var model = new GameObject("Model");
            model.transform.SetParent(_root.transform, worldPositionStays: false);
            _animator = model.AddComponent<Animator>();
        }

        [TearDown]
        public void TearDown()
        {
            // The generator registers what it adds with Undo. Left in the editor's undo history, those records point
            // at objects destroyed below, which Unity then reports as Transform errors.
            Undo.ClearAll();

            foreach (var created in _created)
            {
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void Puts_the_motor_and_agent_on_the_root_and_the_scripts_on_children()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            Assert.AreEqual(
                new[] { typeof(Transform), typeof(CharacterController), typeof(CharacterControllerMotorScript),
                    typeof(NavMeshAgent), typeof(NavMeshObstacle) },
                Types(_root),
                "The root should have only the motor, its CharacterController, the agent and the obstacle.");

            var navigation = Child();
            Assert.IsNotNull(navigation, $"The root should have a child named '{ChildName}'.");
            Assert.AreEqual(
                new[] { typeof(Transform), typeof(FacingScript), typeof(WarpScript), typeof(MovementRestrictionsScript),
                    typeof(MovementSourceManagerScript), typeof(MovementAnimationSyncScript) },
                Types(navigation));

            var locomotion = Group(CharacterSetupArgs.LocomotionChildName);
            Assert.IsNotNull(locomotion, $"'{ChildName}' should have a child named 'Locomotion'.");
            Assert.AreEqual(
                new[] { typeof(Transform), typeof(LocomotionScript), typeof(LocomotionToggleScript),
                    typeof(LocomotionMovementSourceScript) },
                Types(locomotion));

            var destination = Group(CharacterSetupArgs.DestinationChildName);
            Assert.IsNotNull(destination, $"'{ChildName}' should have a child named 'Destination'.");
            Assert.AreEqual(
                new[] { typeof(Transform), typeof(DestinationScript), typeof(DestinationMovementSourceScript) },
                Types(destination));

            Assert.IsNotNull(_animator.GetComponent<RootMotionRelayScript>(), "The Animator should have the relay.");
        }

        [Test]
        public void Sets_every_reference()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            var motor = _root.GetComponent<CharacterControllerMotorScript>();
            var locomotion = Find<LocomotionScript>();
            var destination = Find<DestinationScript>();
            var manager = Find<MovementSourceManagerScript>();

            Assert.AreSame(motor, Field(locomotion, LocomotionScript.MotorFieldName));
            var agent = _root.GetComponent<NavMeshAgent>();
            var obstacle = _root.GetComponent<NavMeshObstacle>();
            Assert.AreSame(agent, Field(destination, DestinationScript.NavMeshAgentFieldName));
            Assert.AreSame(obstacle, Field(destination, DestinationScript.NavMeshObstacleFieldName));

            var restrictions = Find<MovementRestrictionsScript>();
            Assert.AreSame(locomotion, Field(restrictions, MovementRestrictionsScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(restrictions, MovementRestrictionsScript.DestinationFieldName));
            Assert.AreSame(_animator, Field(restrictions, MovementRestrictionsScript.AnimatorFieldName));

            var toggle = Find<LocomotionToggleScript>();
            Assert.AreSame(locomotion, Field(toggle, LocomotionToggleScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(toggle, LocomotionToggleScript.DestinationFieldName));
            Assert.AreSame(restrictions, Field(toggle, LocomotionToggleScript.RestrictionsFieldName));

            var facing = Find<FacingScript>();
            Assert.AreSame(locomotion, Field(facing, FacingScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(facing, FacingScript.DestinationFieldName));

            var warp = Find<WarpScript>();
            Assert.AreSame(_root.transform, Field(warp, WarpScript.CharacterFieldName));
            Assert.AreSame(locomotion, Field(warp, WarpScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(warp, WarpScript.DestinationFieldName));

            var locomotionSource = Find<LocomotionMovementSourceScript>();
            var destinationSource = Find<DestinationMovementSourceScript>();
            Assert.AreSame(locomotion, Field(locomotionSource, LocomotionMovementSourceScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(destinationSource, DestinationMovementSourceScript.DestinationFieldName));

            var sync = Find<MovementAnimationSyncScript>();
            Assert.AreSame(_animator, Field(sync, MovementAnimationSyncScript.AnimatorFieldName));
            Assert.AreSame(manager, Field(sync, MovementAnimationSyncScript.MovementSourceManagerFieldName));

            var relay = _animator.GetComponent<RootMotionRelayScript>();
            Assert.AreSame(motor, Field(relay, RootMotionRelayScript.MotorFieldName));
        }

        // Destination first: while a trip is on, it's the one moving the character.
        [Test]
        public void Lists_the_movement_sources_destination_first()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            CollectionAssert.AreEqual(
                new Object[]
                {
                    Find<DestinationMovementSourceScript>(),
                    Find<LocomotionMovementSourceScript>()
                },
                MovementSources(Find<MovementSourceManagerScript>()));
        }

        [Test]
        public void Sizes_the_agent_and_obstacle_to_the_character_controller()
        {
            var characterController = _root.AddComponent<CharacterController>();
            characterController.radius = 0.4f;
            characterController.height = 1.8f;
            characterController.center = new Vector3(0f, 0.9f, 0f);

            CharacterSetupGenerator.Generate(_root, Args());

            var agent = _root.GetComponent<NavMeshAgent>();
            Assert.AreEqual(0.4f, agent.radius, 0.001f);
            Assert.AreEqual(1.8f, agent.height, 0.001f);
            Assert.AreEqual(0f, agent.baseOffset, 0.001f, "The capsule's bottom is the root's position.");
            Assert.IsFalse(agent.enabled, "The agent should start off, as Destination keeps it while idle.");

            var obstacle = _root.GetComponent<NavMeshObstacle>();
            Assert.AreEqual(NavMeshObstacleShape.Capsule, obstacle.shape);
            Assert.IsFalse(obstacle.carving, "Carving should be off.");
            Assert.AreEqual(0.4f, obstacle.radius, 0.001f);
            Assert.AreEqual(ObstacleHeightReadBack(1.8f), obstacle.height, 0.001f);
            Assert.AreEqual(new Vector3(0f, 0.9f, 0f), obstacle.center);
        }

        [Test]
        public void Uses_the_rigidbody_motor_when_chosen()
        {
            var args = Args();
            args.Motor = CharacterSetupMotor.Rigidbody;

            CharacterSetupGenerator.Generate(_root, args);

            var motor = _root.GetComponent<RigidbodyMotorScript>();
            Assert.IsNotNull(motor, "The root should have the Rigidbody motor.");
            Assert.IsNotNull(_root.GetComponent<Rigidbody>());
            Assert.IsNotNull(_root.GetComponent<CapsuleCollider>());
            Assert.IsNull(_root.GetComponent<CharacterController>(), "There should be no CharacterController.");
            Assert.AreSame(motor, Field(Find<LocomotionScript>(), LocomotionScript.MotorFieldName));
        }

        // Unity's own root motion goes through a CharacterController beside the Animator.
        [Test]
        public void No_relay_for_the_character_controller_motor_with_the_Animator_on_its_GameObject()
        {
            var root = Track(new GameObject("Character on one GameObject"));
            var animator = root.AddComponent<Animator>();
            var args = Args();
            args.Animator = animator;

            CharacterSetupGenerator.Generate(root, args);

            Assert.IsNotNull(root.GetComponent<CharacterControllerMotorScript>(), "Setup failed: no motor.");
            Assert.IsNull(root.GetComponent<RootMotionRelayScript>());
        }

        // Baseline for the test above. Unity's own root motion would move the Animator's GameObject, not the root.
        [Test]
        public void A_relay_for_the_character_controller_motor_with_the_Animator_on_a_child()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            Assert.IsNotNull(_animator.GetComponent<RootMotionRelayScript>());
        }

        [Test]
        public void A_relay_for_the_rigidbody_motor_only_if_chosen()
        {
            var args = Args();
            args.Motor = CharacterSetupMotor.Rigidbody;
            args.RootMotionRelay = false;

            CharacterSetupGenerator.Generate(_root, args);
            Assert.IsNull(_animator.GetComponent<RootMotionRelayScript>(), "No relay should be added when not chosen.");

            args.RootMotionRelay = true;
            CharacterSetupGenerator.Generate(_root, args);
            Assert.IsNotNull(_animator.GetComponent<RootMotionRelayScript>(), "The relay should be added when chosen.");
        }

        [Test]
        public void Without_locomotion_sizes_the_agent_to_a_character_controller_already_there()
        {
            var characterController = _root.AddComponent<CharacterController>();
            characterController.radius = 0.3f;
            var args = Args();
            args.Locomotion = false;

            CharacterSetupGenerator.Generate(_root, args);

            Assert.AreEqual(0.3f, _root.GetComponent<NavMeshAgent>().radius, 0.001f);
        }

        [Test]
        public void Keeps_a_motor_already_on_the_root()
        {
            var motor = _root.AddComponent<CharacterControllerMotorScript>();
            var args = Args();
            args.Motor = CharacterSetupMotor.Rigidbody;

            var result = CharacterSetupGenerator.Generate(_root, args);

            Assert.IsNull(_root.GetComponent<RigidbodyMotorScript>(), "A second motor shouldn't be added.");
            Assert.AreSame(motor, Field(Find<LocomotionScript>(), LocomotionScript.MotorFieldName));
            Assert.AreEqual(1, result.Notes.Count, "Keeping the other motor should be reported.");
        }

        [Test]
        public void Leaves_out_what_is_not_chosen()
        {
            var args = Args();
            args.Locomotion = false;
            args.Obstacle = false;
            args.Facing = false;
            args.Warp = false;
            args.Restrictions = false;
            args.Animator = Maybe.None<Animator>();

            CharacterSetupGenerator.Generate(_root, args);

            Assert.IsNotNull(Find<DestinationScript>(), "Setup failed: no DestinationScript.");
            Assert.IsNull(_root.GetComponent<NavMeshObstacle>());
            Assert.IsNull(_root.GetComponent<CharacterMotorScript>(), "Only Locomotion uses a motor.");
            Assert.IsNull(_root.GetComponent<CharacterController>());
            Assert.IsNull(Find<LocomotionScript>());
            Assert.IsNull(Find<LocomotionToggleScript>());
            Assert.IsNull(Find<FacingScript>());
            Assert.IsNull(Find<WarpScript>());
            Assert.IsNull(Find<MovementRestrictionsScript>());
            Assert.IsNull(Find<MovementSourceManagerScript>());
            Assert.IsNull(Find<MovementAnimationSyncScript>());
            Assert.IsNull(_animator.GetComponent<RootMotionRelayScript>());
        }

        // Restrictions disable a character through the toggle, so Locomotion gets one without Destination too.
        [Test]
        public void Locomotion_without_destination_gets_a_toggle_reading_the_restrictions()
        {
            var args = Args();
            args.Destination = false;

            CharacterSetupGenerator.Generate(_root, args);

            var toggle = Find<LocomotionToggleScript>();
            Assert.IsNotNull(toggle, "Locomotion with restrictions should get a toggle.");
            Assert.AreSame(Find<LocomotionScript>(), Field(toggle, LocomotionToggleScript.LocomotionFieldName));
            Assert.AreSame(Find<MovementRestrictionsScript>(),
                Field(toggle, LocomotionToggleScript.RestrictionsFieldName));
            Assert.IsNull(Field(toggle, LocomotionToggleScript.DestinationFieldName));
        }

        [Test]
        public void No_toggle_for_locomotion_alone()
        {
            var args = Args();
            args.Destination = false;
            args.Restrictions = false;

            CharacterSetupGenerator.Generate(_root, args);

            Assert.IsNotNull(Find<LocomotionScript>(), "Setup failed: no LocomotionScript.");
            Assert.IsNull(Find<LocomotionToggleScript>(), "With nothing to switch with, Locomotion needs no toggle.");
        }

        [Test]
        public void Only_the_movement_sources_for_the_choices_are_added()
        {
            var args = Args();
            args.Destination = false;

            CharacterSetupGenerator.Generate(_root, args);

            Assert.IsNull(Find<DestinationMovementSourceScript>());
            CollectionAssert.AreEqual(
                new Object[] { Find<LocomotionMovementSourceScript>() },
                MovementSources(Find<MovementSourceManagerScript>()));
        }

        [Test]
        public void Sets_the_settings_assets_given()
        {
            var locomotionSettings = Track(ScriptableObject.CreateInstance<LocomotionSettingsScriptableObject>());
            var destinationSettings = Track(ScriptableObject.CreateInstance<DestinationSettingsScriptableObject>());
            var agentModes = Track(ScriptableObject.CreateInstance<NavMeshAgentModesScriptableObject>());
            var args = Args();
            args.LocomotionSettings = locomotionSettings;
            args.DestinationSettings = destinationSettings;
            args.AgentModes = agentModes;

            CharacterSetupGenerator.Generate(_root, args);

            var locomotion = Find<LocomotionScript>();
            var destination = Find<DestinationScript>();
            AssertAsset(locomotionSettings, locomotion, LocomotionScript.SettingsFieldName);
            AssertAsset(destinationSettings, destination, DestinationScript.SettingsFieldName);
            Assert.AreSame(agentModes, Field(destination, DestinationScript.ModesFieldName));
        }

        [Test]
        public void Running_again_adds_nothing()
        {
            CharacterSetupGenerator.Generate(_root, Args());
            var components = AllComponents().Count;

            var result = CharacterSetupGenerator.Generate(_root, Args());

            CollectionAssert.IsEmpty(result.Added);
            CollectionAssert.IsEmpty(result.Notes);
            Assert.AreEqual(components, AllComponents().Count, "No components should be added.");
        }

        // As set up before the child existed: scripts on the root are kept there, and wired.
        [Test]
        public void Keeps_scripts_already_on_the_character_and_sets_their_references()
        {
            var locomotion = _root.AddComponent<LocomotionScript>();

            var result = CharacterSetupGenerator.Generate(_root, Args());

            Assert.AreEqual(1, _root.GetComponentsInChildren<LocomotionScript>().Length,
                "A second LocomotionScript shouldn't be added.");
            var motor = _root.GetComponent<CharacterControllerMotorScript>();
            Assert.AreSame(motor, Field(locomotion, LocomotionScript.MotorFieldName));
            Assert.AreSame(locomotion, Field(Find<WarpScript>(), WarpScript.LocomotionFieldName));
            CollectionAssert.Contains(result.Kept, "LocomotionScript on 'Character'");
        }

        [Test]
        public void Leaves_references_already_set()
        {
            var other = Track(new GameObject("Other")).transform;
            var navigation = new GameObject(ChildName);
            navigation.transform.SetParent(_root.transform, worldPositionStays: false);
            var warp = navigation.AddComponent<WarpScript>();
            var serializedWarp = new SerializedObject(warp);
            serializedWarp.FindProperty(WarpScript.CharacterFieldName).objectReferenceValue = other;
            serializedWarp.ApplyModifiedPropertiesWithoutUndo();

            var result = CharacterSetupGenerator.Generate(_root, Args());

            Assert.AreSame(other, Field(warp, WarpScript.CharacterFieldName));
            Assert.AreEqual(1, result.Notes.Count, "The reference left as it was should be reported.");
        }

        [Test]
        public void Uses_a_child_already_there_with_the_name()
        {
            var navigation = new GameObject(ChildName);
            navigation.transform.SetParent(_root.transform, worldPositionStays: false);

            CharacterSetupGenerator.Generate(_root, Args());

            Assert.AreEqual(2, _root.transform.childCount, "No other child should be added.");
            Assert.IsNotNull(navigation.GetComponent<WarpScript>());
            Assert.IsNotNull(navigation.GetComponentInChildren<LocomotionScript>());
        }

        // Only those with something on them: a character without Locomotion has no Locomotion child.
        [Test]
        public void Makes_the_Locomotion_and_Destination_children_only_for_the_choices()
        {
            var args = Args();
            args.Locomotion = false;

            CharacterSetupGenerator.Generate(_root, args);

            Assert.IsNotNull(Group(CharacterSetupArgs.DestinationChildName), "Setup failed: no Destination child.");
            Assert.IsNull(Group(CharacterSetupArgs.LocomotionChildName));
        }

        [Test]
        public void Sets_the_logger_on_every_script_with_a_logger_field()
        {
            var logger = _root.AddComponent<LoggerScript>();
            var args = Args();
            args.Logger = logger;

            CharacterSetupGenerator.Generate(_root, args);

            Assert.AreSame(logger, Field(Find<LocomotionScript>(), LocomotionScript.LoggerFieldName));
            Assert.AreSame(logger, Field(Find<DestinationScript>(), DestinationScript.LoggerFieldName));
            Assert.AreSame(logger, Field(Find<LocomotionToggleScript>(), LocomotionToggleScript.LoggerFieldName));
            Assert.AreSame(logger, Field(Find<FacingScript>(), FacingScript.LoggerFieldName));
            Assert.AreSame(logger,
                Field(Find<MovementRestrictionsScript>(), MovementRestrictionsScript.LoggerFieldName));
            Assert.AreSame(logger,
                Field(Find<LocomotionMovementSourceScript>(), LocomotionMovementSourceScript.LoggerFieldName));
            Assert.AreSame(logger,
                Field(Find<DestinationMovementSourceScript>(), DestinationMovementSourceScript.LoggerFieldName));
            Assert.AreSame(logger,
                Field(Find<MovementAnimationSyncScript>(), MovementAnimationSyncScript.LoggerFieldName));
        }

        [Test]
        public void Preview_changes_nothing_and_lists_what_it_would_add()
        {
            var components = AllComponents().Count;

            var preview = CharacterSetupGenerator.Preview(_root, Args());

            Assert.AreEqual(components, AllComponents().Count, "The preview shouldn't add anything.");
            Assert.IsNull(Child(), "The preview shouldn't add the child.");

            var result = CharacterSetupGenerator.Generate(_root, Args());
            CollectionAssert.AreEqual(result.Added, preview.Added);
        }

        [Test]
        public void Undo_removes_everything_it_added()
        {
            var components = AllComponents().Count;
            CharacterSetupGenerator.Generate(_root, Args());
            Assert.IsNotNull(Child(), "Setup failed: no child added.");

            Undo.PerformUndo();

            Assert.IsNull(Child(), "The child should be removed.");
            Assert.AreEqual(components, AllComponents().Count, "Every component added should be removed.");
        }

        CharacterSetupArgs Args() => new() { Animator = _animator };

        // What NavMeshObstacle.height reads back for a capsule obstacle given this height. Unity keeps the obstacle's
        // size as half extents, and its height getter returns half the height set, so compare with that rather than
        // the height itself.
        float ObstacleHeightReadBack(float height)
        {
            var obstacle = Track(new GameObject("Obstacle")).AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.height = height;
            return obstacle.height;
        }

        // Anywhere on the character.
        T Find<T>() where T : Component => _root.GetComponentInChildren<T>(includeInactive: true);

        // A child of the child (Locomotion's or Destination's).
        GameObject Group(string name)
        {
            var navigation = Child();
            var group = navigation != null ? navigation.transform.Find(name) : null;
            return group != null ? group.gameObject : null;
        }

        static Type[] Types(GameObject obj) => obj.GetComponents<Component>().Select(x => x.GetType()).ToArray();

        GameObject Child()
        {
            var child = _root.transform.Find(ChildName);
            return child != null ? child.gameObject : null;
        }

        List<Component> AllComponents() => _root.GetComponentsInChildren<Component>(includeInactive: true).ToList();

        static Object Field(Component target, string fieldName) =>
            new SerializedObject(target).FindProperty(fieldName).objectReferenceValue;

        static Object[] MovementSources(MovementSourceManagerScript manager)
        {
            var array = new SerializedObject(manager)
                .FindProperty(MovementSourceManagerScript.MovementSourceScriptsFieldName);

            return Enumerable.Range(0, array.arraySize)
                .Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue)
                .ToArray();
        }

        static void AssertAsset(ScriptableObject asset, Component target, string fieldName)
        {
            var source = new SerializedObject(target).FindProperty(fieldName);
            Assert.AreEqual(
                SerializedSourceInternals.ScriptableObjectTypeValue,
                source.FindPropertyRelative(SerializedSourceInternals.TypeFieldName).intValue,
                $"{target.GetType().Name}'s {fieldName} should be set to an asset.");
            var scriptableObject = source.FindPropertyRelative(SerializedSourceInternals.ScriptableObjectFieldName);
            Assert.AreSame(asset, scriptableObject.objectReferenceValue);
        }

        // A GameObject goes into the preview scene; its children follow it there when parented.
        T Track<T>(T obj) where T : Object
        {
            if (obj is GameObject gameObject)
                SceneManager.MoveGameObjectToScene(gameObject, _scene);

            _created.Add(obj);
            return obj;
        }
    }
}
