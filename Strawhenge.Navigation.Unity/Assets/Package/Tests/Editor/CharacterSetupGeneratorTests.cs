using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor.Tests
{
    // The character setup tool puts the motor, NavMeshAgent and NavMeshObstacle on the character's root and the
    // package's other scripts on a child, with every reference between them set, adding only what's missing.
    //
    // Each test builds its character in a new, empty scene, beside whatever is open, and closes it afterwards, so
    // nothing is left in the open scene.
    public class CharacterSetupGeneratorTests
    {
        const string ChildName = CharacterSetupArgs.DefaultChildName;

        readonly List<Object> _created = new();

        Scene _previousActiveScene;
        Scene _scene;
        GameObject _root;
        Animator _animator;

        [SetUp]
        public void SetUp()
        {
            _previousActiveScene = SceneManager.GetActiveScene();
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_scene);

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

            if (_previousActiveScene.IsValid())
                SceneManager.SetActiveScene(_previousActiveScene);

            EditorSceneManager.CloseScene(_scene, removeScene: true);
        }

        [Test]
        public void Puts_the_motor_and_agent_on_the_root_and_the_scripts_on_a_child()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            Assert.IsNotNull(_root.GetComponent<CharacterController>(), "The root should have a CharacterController.");
            Assert.IsNotNull(_root.GetComponent<CharacterControllerMotorScript>(), "The root should have the motor.");
            Assert.IsNotNull(_root.GetComponent<NavMeshAgent>(), "The root should have a NavMeshAgent.");
            Assert.IsNotNull(_root.GetComponent<NavMeshObstacle>(), "The root should have a NavMeshObstacle.");

            var child = Child();
            Assert.IsNotNull(child, $"The root should have a child named '{ChildName}'.");
            Assert.IsNotNull(child.GetComponent<LocomotionScript>());
            Assert.IsNotNull(child.GetComponent<DestinationScript>());
            Assert.IsNotNull(child.GetComponent<LocomotionToggleScript>());
            Assert.IsNotNull(child.GetComponent<FacingScript>());
            Assert.IsNotNull(child.GetComponent<WarpScript>());
            Assert.IsNotNull(child.GetComponent<MovementSourceManagerScript>());
            Assert.IsNotNull(child.GetComponent<LocomotionMovementSourceScript>());
            Assert.IsNotNull(child.GetComponent<DestinationMovementSourceScript>());
            Assert.IsNotNull(child.GetComponent<MovementAnimationSyncScript>());
            Assert.IsNotNull(_animator.GetComponent<RootMotionRelayScript>(), "The Animator should have the relay.");

            Assert.AreEqual(
                new[] { typeof(Transform), typeof(CharacterController), typeof(CharacterControllerMotorScript),
                    typeof(NavMeshAgent), typeof(NavMeshObstacle) },
                _root.GetComponents<Component>().Select(x => x.GetType()).ToArray(),
                "The root should have only the motor, its CharacterController, the agent and the obstacle.");
        }

        [Test]
        public void Sets_every_reference()
        {
            CharacterSetupGenerator.Generate(_root, Args());

            var child = Child();
            var motor = _root.GetComponent<CharacterControllerMotorScript>();
            var locomotion = child.GetComponent<LocomotionScript>();
            var destination = child.GetComponent<DestinationScript>();
            var manager = child.GetComponent<MovementSourceManagerScript>();

            Assert.AreSame(motor, Field(locomotion, LocomotionScript.MotorFieldName));
            var agent = _root.GetComponent<NavMeshAgent>();
            var obstacle = _root.GetComponent<NavMeshObstacle>();
            Assert.AreSame(agent, Field(destination, DestinationScript.NavMeshAgentFieldName));
            Assert.AreSame(obstacle, Field(destination, DestinationScript.NavMeshObstacleFieldName));

            var toggle = child.GetComponent<LocomotionToggleScript>();
            Assert.AreSame(locomotion, Field(toggle, LocomotionToggleScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(toggle, LocomotionToggleScript.DestinationFieldName));

            var facing = child.GetComponent<FacingScript>();
            Assert.AreSame(locomotion, Field(facing, FacingScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(facing, FacingScript.DestinationFieldName));

            var warp = child.GetComponent<WarpScript>();
            Assert.AreSame(_root.transform, Field(warp, WarpScript.CharacterFieldName));
            Assert.AreSame(locomotion, Field(warp, WarpScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(warp, WarpScript.DestinationFieldName));

            var locomotionSource = child.GetComponent<LocomotionMovementSourceScript>();
            var destinationSource = child.GetComponent<DestinationMovementSourceScript>();
            Assert.AreSame(locomotion, Field(locomotionSource, LocomotionMovementSourceScript.LocomotionFieldName));
            Assert.AreSame(destination, Field(destinationSource, DestinationMovementSourceScript.DestinationFieldName));

            var sync = child.GetComponent<MovementAnimationSyncScript>();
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

            var child = Child();
            CollectionAssert.AreEqual(
                new Object[]
                {
                    child.GetComponent<DestinationMovementSourceScript>(),
                    child.GetComponent<LocomotionMovementSourceScript>()
                },
                MovementSources(child.GetComponent<MovementSourceManagerScript>()));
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
            Assert.AreSame(motor, Field(Child().GetComponent<LocomotionScript>(), LocomotionScript.MotorFieldName));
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
            Assert.AreSame(motor, Field(Child().GetComponent<LocomotionScript>(), LocomotionScript.MotorFieldName));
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
            args.Animator = null;

            CharacterSetupGenerator.Generate(_root, args);

            var child = Child();
            Assert.IsNotNull(child.GetComponent<DestinationScript>(), "Setup failed: no DestinationScript.");
            Assert.IsNull(_root.GetComponent<NavMeshObstacle>());
            Assert.IsNull(_root.GetComponent<CharacterMotorScript>(), "Only Locomotion uses a motor.");
            Assert.IsNull(_root.GetComponent<CharacterController>());
            Assert.IsNull(child.GetComponent<LocomotionScript>());
            Assert.IsNull(child.GetComponent<LocomotionToggleScript>());
            Assert.IsNull(child.GetComponent<FacingScript>());
            Assert.IsNull(child.GetComponent<WarpScript>());
            Assert.IsNull(child.GetComponent<MovementSourceManagerScript>());
            Assert.IsNull(child.GetComponent<MovementAnimationSyncScript>());
            Assert.IsNull(_animator.GetComponent<RootMotionRelayScript>());
        }

        [Test]
        public void Only_the_movement_sources_for_the_choices_are_added()
        {
            var args = Args();
            args.Destination = false;

            CharacterSetupGenerator.Generate(_root, args);

            var child = Child();
            Assert.IsNull(child.GetComponent<DestinationMovementSourceScript>());
            CollectionAssert.AreEqual(
                new Object[] { child.GetComponent<LocomotionMovementSourceScript>() },
                MovementSources(child.GetComponent<MovementSourceManagerScript>()));
        }

        [Test]
        public void Sets_the_settings_assets_given()
        {
            var args = Args();
            args.LocomotionSettings = Track(ScriptableObject.CreateInstance<LocomotionSettingsScriptableObject>());
            args.DestinationSettings = Track(ScriptableObject.CreateInstance<DestinationSettingsScriptableObject>());
            args.AgentModes = Track(ScriptableObject.CreateInstance<NavMeshAgentModesScriptableObject>());
            args.ClipsSettings = Track(ScriptableObject.CreateInstance<AnimationClipsSettingsScriptableObject>());

            CharacterSetupGenerator.Generate(_root, args);

            var child = Child();
            var locomotion = child.GetComponent<LocomotionScript>();
            var destination = child.GetComponent<DestinationScript>();
            var sync = child.GetComponent<MovementAnimationSyncScript>();
            AssertAsset(args.LocomotionSettings, locomotion, LocomotionScript.SettingsFieldName);
            AssertAsset(args.DestinationSettings, destination, DestinationScript.SettingsFieldName);
            AssertAsset(args.ClipsSettings, sync, MovementAnimationSyncScript.ClipsSettingsFieldName);
            Assert.AreSame(args.AgentModes, Field(destination, DestinationScript.ModesFieldName));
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

            Assert.IsNull(Child().GetComponent<LocomotionScript>(), "A second LocomotionScript shouldn't be added.");
            var motor = _root.GetComponent<CharacterControllerMotorScript>();
            Assert.AreSame(motor, Field(locomotion, LocomotionScript.MotorFieldName));
            Assert.AreSame(locomotion, Field(Child().GetComponent<WarpScript>(), WarpScript.LocomotionFieldName));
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
            Assert.IsNotNull(navigation.GetComponent<LocomotionScript>());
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
                SerializedSourceFields.ScriptableObjectType,
                source.FindPropertyRelative(SerializedSourceFields.Type).intValue,
                $"{target.GetType().Name}'s {fieldName} should be set to an asset.");
            var scriptableObject = source.FindPropertyRelative(SerializedSourceFields.ScriptableObject);
            Assert.AreSame(asset, scriptableObject.objectReferenceValue);
        }

        T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
