using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using Strawhenge.Navigation.Unity.Warp;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // WarpScript warps through whatever is moving the character: Destination on a trip, Locomotion while it's on,
    // or else the transform.
    public class WarpScriptTests
    {
        const float SettleTime = 0.3f;
        const float Timeout = 10f;
        const float PositionTolerance = 0.1f;
        const float ArrivalTolerance = 0.5f;

        static readonly Vector3 Elsewhere = new(-10f, 0f, 8f);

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
        public IEnumerator Warps_through_locomotion_while_it_is_on()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), new Vector3(0f, 1.05f, 0f), _created);
            var warp = locomotion.gameObject.AddComponent<WarpScript>();
            yield return new WaitForSeconds(SettleTime);
            Assert.IsTrue(warp.WarpsThroughLocomotion, "Setup failed: Locomotion isn't on.");

            var position = new Vector3(10f, 1.05f, 0f);
            warp.Warp(position);
            yield return new WaitForSeconds(SettleTime);

            Assert.AreEqual(position.x, locomotion.transform.position.x, PositionTolerance,
                "The character should stay where it was put.");
        }

        [UnityTest]
        public IEnumerator Warps_through_destination_on_a_trip()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            var destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            var warp = destination.gameObject.AddComponent<WarpScript>();
            yield return null;

            var target = new Vector3(10f, 0f, 0f);
            var results = new List<DestinationResult>();
            destination.DestinationController.GoTo(DestinationArgs
                .GoToExactly(target)
                .WithSpeed(5f)
                .Callback(results.Add)
                .Build());
            yield return WaitUntil(() => destination.transform.position.x > 1f);
            Assert.IsTrue(warp.WarpsThroughDestination, "Setup failed: no trip in progress.");

            warp.Warp(Elsewhere);
            Assert.Less(Vector3.Distance(Elsewhere, destination.transform.position), PositionTolerance,
                "The character should be at the new position straight away.");

            yield return WaitUntil(() => results.Count > 0);
            yield return null;

            Assert.AreEqual(1, results.Count, "The request should be called back exactly once.");
            Assert.AreSame(DestinationResult.Arrived, results[0]);
            Assert.Less(Vector3.Distance(target, destination.transform.position), ArrivalTolerance);
        }

        // An object with Destination only (like a trolley), standing still.
        [UnityTest]
        public IEnumerator Moves_the_transform_while_destination_is_idle()
        {
            var destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            var warp = destination.gameObject.AddComponent<WarpScript>();
            yield return null;
            Assert.IsFalse(warp.WarpsThroughDestination, "Setup failed: a trip is in progress.");

            var rotation = Quaternion.Euler(0f, 90f, 0f);
            warp.Warp(Elsewhere, rotation);
            yield return null;

            Assert.Less(Vector3.Distance(Elsewhere, destination.transform.position), PositionTolerance);
            Assert.Less(Quaternion.Angle(rotation, destination.transform.rotation), 1f, "Wrong facing.");
            Assert.IsFalse(destination.GetComponent<NavMeshAgent>().enabled, "The agent should stay off.");
        }

        [UnityTest]
        public IEnumerator Moves_the_transform_without_destination_or_locomotion()
        {
            var obj = new GameObject("Object");
            _created.Add(obj);
            var warp = obj.AddComponent<WarpScript>();
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            obj.transform.rotation = rotation;
            yield return null;

            warp.Warp(Elsewhere);

            Assert.AreEqual(Elsewhere, obj.transform.position);
            Assert.Less(Quaternion.Angle(rotation, obj.transform.rotation), 1f, "The facing should be kept.");
        }

        // As the character setup tool lays it out: WarpScript on a child, the motor on the root.
        [UnityTest]
        public IEnumerator Moves_the_motors_transform_from_a_child()
        {
            var root = CreateRoot();
            // Adds the CharacterController it requires.
            root.AddComponent<CharacterControllerMotorScript>();
            var navigation = CreateChild(root);
            var warp = navigation.AddComponent<WarpScript>();
            root.SetActive(true);
            yield return null;

            warp.Warp(Elsewhere);

            Assert.AreEqual(Elsewhere, root.transform.position, "The root should be moved.");
            Assert.AreEqual(Vector3.zero, navigation.transform.localPosition, "The child should stay on the root.");
        }

        // An object with Destination only, its NavMeshAgent on the root.
        [UnityTest]
        public IEnumerator Moves_the_NavMeshAgents_transform_from_a_child()
        {
            var root = CreateRoot();
            root.AddComponent<NavMeshAgent>().enabled = false;
            var navigation = CreateChild(root);
            var warp = navigation.AddComponent<WarpScript>();
            root.SetActive(true);
            yield return null;

            warp.Warp(Elsewhere);

            Assert.AreEqual(Elsewhere, root.transform.position, "The root should be moved.");
            Assert.AreEqual(Vector3.zero, navigation.transform.localPosition, "The child should stay on the root.");
        }

        [UnityTest]
        public IEnumerator Moves_the_character_it_is_given()
        {
            var obj = new GameObject("Object");
            _created.Add(obj);
            var character = new GameObject("Character");
            _created.Add(character);
            var warp = obj.AddComponent<WarpScript>();
            warp.SetCharacter(character.transform);
            yield return null;

            warp.Warp(Elsewhere);

            Assert.AreEqual(Elsewhere, character.transform.position, "The character given should be moved.");
            Assert.AreEqual(Vector3.zero, obj.transform.position, "The warp script's own transform should stay put.");
        }

        // Built inactive, so the child is added before any Awake runs.
        GameObject CreateRoot()
        {
            var root = new GameObject("Character");
            root.SetActive(false);
            _created.Add(root);
            return root;
        }

        static GameObject CreateChild(GameObject root)
        {
            var navigation = new GameObject("Navigation");
            navigation.transform.SetParent(root.transform, worldPositionStays: false);
            return navigation;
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
