using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.MovementSource.Destination;
using Strawhenge.Navigation.Unity.MovementSource.Locomotion;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The package's scripts on a child of the character's root, with the motor and NavMeshAgent on the root, as the
    // character setup tool lays them out. Their references are left unset, so they find what they need themselves,
    // through the parents.
    public class ChildLayoutTests
    {
        const float SettleTime = 0.3f;
        const float Timeout = 10f;
        const float Speed = 3f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Start = new(0f, 1.05f, 0f);
        static readonly Vector3 Target = new(10f, 0f, 0f);

        readonly List<Object> _created = new();
        NavMeshDataInstance _navMesh;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_navMesh.valid)
                _navMesh.Remove();

            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Locomotion_on_a_child_moves_the_root_by_its_motor()
        {
            CreateGround();
            var root = CreateRoot(Start, motor: true, navMeshAgent: false);
            var navigation = CreateChild(root);
            var locomotion = AddLocomotion(navigation);
            root.SetActive(true);
            yield return Wait(SettleTime);

            locomotion.LocomotionController.Move(Vector3.forward);
            yield return Wait(1f);

            Assert.Greater(root.transform.position.z, 0.5f, "The root should have moved forward.");
            Assert.AreEqual(Vector3.zero, navigation.transform.localPosition, "The child should move with the root.");
        }

        [UnityTest]
        public IEnumerator Destination_on_a_child_moves_the_root_by_its_agent()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            var root = CreateRoot(Vector3.zero, motor: false, navMeshAgent: true);
            root.GetComponent<NavMeshAgent>().baseOffset = 0f;
            var destination = AddDestination(CreateChild(root));
            root.SetActive(true);
            yield return null;

            var results = new List<DestinationResult>();
            destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(Target)
                .WithSpeed(Speed)
                .Callback(results.Add)
                .Build());
            yield return WaitUntil(() => results.Count > 0);

            Assert.AreEqual(1, results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, results[0]);
            Assert.Less(Flat(Target - root.transform.position).magnitude, ArrivalTolerance);
        }

        // With _destination unset, the toggle finds it beside Locomotion: without it, Locomotion would stay on
        // during the trip.
        [UnityTest]
        public IEnumerator The_toggle_on_a_child_finds_locomotion_and_destination()
        {
            CreateGround();
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(60f, 60f)));
            var root = CreateRoot(Start, motor: true, navMeshAgent: true);
            var navigation = CreateChild(root);
            var locomotion = AddLocomotion(navigation);
            var destination = AddDestination(navigation);
            navigation.AddComponent<LocomotionToggleScript>().SetLogger(new FakeLogger());
            root.SetActive(true);
            yield return Wait(SettleTime);
            Assert.IsTrue(locomotion.enabled, "Locomotion should be on without a trip.");

            var results = new List<DestinationResult>();
            destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(Target)
                .WithSpeed(Speed)
                .Callback(results.Add)
                .Build());

            Assert.IsFalse(locomotion.enabled, "Locomotion should be off during a trip.");

            yield return WaitUntil(() => results.Count > 0);
            Assert.AreEqual(1, results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, results[0]);
            Assert.Less(Flat(Target - root.transform.position).magnitude, ArrivalTolerance);
        }

        [UnityTest]
        public IEnumerator Movement_source_scripts_on_a_child_find_their_scripts()
        {
            var root = CreateRoot(Start, motor: true, navMeshAgent: true);
            var navigation = CreateChild(root);
            AddLocomotion(navigation);
            AddDestination(navigation);
            var locomotionSource = navigation.AddComponent<LocomotionMovementSourceScript>();
            locomotionSource.SetLogger(new FakeLogger());
            var destinationSource = navigation.AddComponent<DestinationMovementSourceScript>();
            destinationSource.SetLogger(new FakeLogger());
            root.SetActive(true);
            yield return null;

            Assert.IsInstanceOf<LocomotionMovementSource>(locomotionSource.MovementSource);
            Assert.IsInstanceOf<DestinationMovementSource>(destinationSource.MovementSource);
        }

        // Rather than throwing, as it did before it looked for one.
        [Test]
        public void A_movement_source_script_without_its_script_never_moves_the_character()
        {
            var obj = new GameObject("Navigation");
            _created.Add(obj);
            var source = obj.AddComponent<LocomotionMovementSourceScript>();
            var logger = new FakeLogger(expectErrors: true);
            source.SetLogger(logger);

            Assert.AreSame(NullMovementSource.Instance, source.MovementSource);
            CollectionAssert.AreEqual(new[] { "'LocomotionScript' not found in hierarchy or parents." }, logger.Errors);
        }

        void CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);
        }

        // Built inactive, so the children are added and set up before any Awake runs. The capsule is 2 m tall and
        // centred on the transform, and the agent's base offset puts the transform 1 m above the NavMesh, so both
        // stand the character on the ground.
        GameObject CreateRoot(Vector3 position, bool motor, bool navMeshAgent)
        {
            var root = new GameObject("Character");
            root.SetActive(false);
            root.transform.position = position;
            _created.Add(root);

            if (motor)
            {
                // Adds the CharacterController it requires.
                root.AddComponent<CharacterControllerMotorScript>();
            }

            if (navMeshAgent)
            {
                // Starts disabled, as Destination keeps it while idle.
                var agent = root.AddComponent<NavMeshAgent>();
                agent.baseOffset = 1f;
                agent.enabled = false;
            }

            return root;
        }

        static GameObject CreateChild(GameObject root)
        {
            var navigation = new GameObject("Navigation");
            navigation.transform.SetParent(root.transform, worldPositionStays: false);
            return navigation;
        }

        // The motor isn't set: it's found on the root.
        static LocomotionScript AddLocomotion(GameObject navigation)
        {
            var locomotion = navigation.AddComponent<LocomotionScript>();
            locomotion.SetSettings(new FakeLocomotionSettings());
            locomotion.SetLogger(new FakeLogger());
            return locomotion;
        }

        // The NavMeshAgent isn't set: it's found on the root.
        static DestinationScript AddDestination(GameObject navigation)
        {
            var destination = navigation.AddComponent<DestinationScript>();
            destination.SetModes(new FakeNavMeshAgentModes(NavMesh.AllAreas, NavMesh.AllAreas));
            destination.SetSettings(DefaultDestinationSettings.Instance);
            destination.SetLogger(new FakeLogger());
            return destination;
        }

        static Vector3 Flat(Vector3 vector) => new(vector.x, 0f, vector.z);

        static IEnumerator Wait(float seconds)
        {
            var elapsed = 0f;

            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
        }

        static IEnumerator WaitUntil(Func<bool> condition)
        {
            var elapsed = 0f;

            while (!condition() && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
        }
    }
}
