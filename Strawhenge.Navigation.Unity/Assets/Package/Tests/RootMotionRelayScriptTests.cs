using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Root motion the motor doesn't take (it's off while Destination moves the character, as during Destination's
    // pivots) moves the character's root when the Animator is on a child of it, rather than the Animator's own
    // GameObject, so the model stays on the character.
    public class RootMotionRelayScriptTests
    {
        static readonly Vector3 DeltaPosition = new(1f, 0f, 2f);
        static readonly Quaternion DeltaRotation = Quaternion.Euler(0f, 90f, 0f);

        const string BuiltinRootMotionOutsideOnAnimatorMove =
            "Calling ApplyBuiltinRootMotion can only be done during OnAnimatorMove";

        readonly List<Object> _created = new();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        // The Rigidbody motor is off until Locomotion turns it on, so it doesn't take the root motion.
        [UnityTest]
        public IEnumerator Moves_the_root_with_the_Animator_on_a_child_when_the_motor_does_not_take_it()
        {
            var root = CreateRoot();
            root.AddComponent<RigidbodyMotorScript>();
            var model = CreateModel(root);
            var relay = model.AddComponent<RootMotionRelayScript>();
            root.SetActive(true);
            yield return null;

            relay.ApplyRootMotion(DeltaPosition, DeltaRotation);

            AssertMovedByTheDelta(root.transform);
            AssertStillOnTheRoot(model.transform);
        }

        // A character with Destination only: no motor, its NavMeshAgent's GameObject is its root.
        [UnityTest]
        public IEnumerator Moves_the_root_with_the_Animator_on_a_child_without_a_motor()
        {
            var root = CreateRoot();
            root.AddComponent<NavMeshAgent>().enabled = false;
            var model = CreateModel(root);
            var relay = model.AddComponent<RootMotionRelayScript>();
            root.SetActive(true);
            yield return null;

            relay.ApplyRootMotion(DeltaPosition, DeltaRotation);

            AssertMovedByTheDelta(root.transform);
            AssertStillOnTheRoot(model.transform);
        }

        // The Animator's own root motion moves its GameObject, the root here, as before. Called here outside
        // OnAnimatorMove, ApplyBuiltinRootMotion only warns that it can't be: the warning is how the test sees it was
        // called. The delta given isn't applied by hand.
        [UnityTest]
        public IEnumerator Leaves_it_to_the_Animator_with_the_Animator_on_the_root()
        {
            var root = CreateRoot();
            root.AddComponent<RigidbodyMotorScript>();
            AddAnimator(root);
            var relay = root.AddComponent<RootMotionRelayScript>();
            root.SetActive(true);
            yield return null;

            LogAssert.Expect(LogType.Warning, BuiltinRootMotionOutsideOnAnimatorMove);
            relay.ApplyRootMotion(DeltaPosition, DeltaRotation);

            Assert.Less(root.transform.position.magnitude, 0.01f, "The root shouldn't be moved by the delta given.");
        }

        GameObject CreateRoot()
        {
            var root = new GameObject("Character");
            root.SetActive(false);
            _created.Add(root);
            return root;
        }

        GameObject CreateModel(GameObject root)
        {
            var model = new GameObject("Model");
            model.transform.SetParent(root.transform, worldPositionStays: false);
            AddAnimator(model);
            return model;
        }

        void AddAnimator(GameObject obj)
        {
            var animator = obj.AddComponent<Animator>();
            animator.runtimeAnimatorController = TestAnimatorController.Create();
            _created.Add(animator.runtimeAnimatorController);
        }

        static void AssertMovedByTheDelta(Transform root)
        {
            Assert.Less(Vector3.Distance(DeltaPosition, root.position), 0.01f, "The root should be moved.");
            Assert.Less(Quaternion.Angle(DeltaRotation, root.rotation), 0.1f, "The root should be turned.");
        }

        static void AssertStillOnTheRoot(Transform model)
        {
            Assert.Less(model.localPosition.magnitude, 0.01f, "The model should stay where it is on the root.");
            Assert.Less(Quaternion.Angle(Quaternion.identity, model.localRotation), 0.1f, "The model shouldn't turn.");
        }
    }
}
