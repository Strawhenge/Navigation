using NUnit.Framework;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Warping through LocomotionController with each real motor: the character stays where it was put, and moves
    // on from there. An enabled CharacterController keeps its own position, so a transform set without telling it
    // was undone by its next move.
    [TestFixture(TestMotor.CharacterController)]
    [TestFixture(TestMotor.Rigidbody)]
    public class LocomotionWarpTests
    {
        const float PlatformHeight = 3f;
        const float SettleTime = 0.3f;
        const float PositionTolerance = 0.1f;
        const float HeightTolerance = 0.15f;

        // On the platform, with the capsule's feet (1 m below position) on its top.
        static readonly Vector3 OnThePlatform = new(10f, PlatformHeight + 1f, 0f);

        readonly List<Object> _created = new();
        readonly TestMotor _testMotor;
        LocomotionScript _locomotion;
        ICharacterMotor _motor;

        public LocomotionWarpTests(TestMotor testMotor)
        {
            _testMotor = testMotor;
        }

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

        [UnityTest]
        public IEnumerator Warped_character_stays_where_it_was_put()
        {
            yield return CreateCharacterOnTheGround();

            _locomotion.LocomotionController.Warp(OnThePlatform, Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(SettleTime);

            AssertNear(OnThePlatform, _motor.Position);
            Assert.IsTrue(_motor.IsGrounded, "The character should be on the platform.");
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), _motor.Rotation), 1f, "Wrong facing.");
        }

        [UnityTest]
        public IEnumerator Warped_character_moves_on_from_where_it_was_put()
        {
            yield return CreateCharacterOnTheGround();
            var controller = _locomotion.LocomotionController;
            controller.Move(Vector3.forward);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(_motor.Position.z, 0.5f, "Setup failed: the character never moved.");

            controller.Warp(OnThePlatform, Quaternion.identity);
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(OnThePlatform.x, _motor.Position.x, PositionTolerance, "The character left the platform sideways.");
            Assert.AreEqual(OnThePlatform.y, _motor.Position.y, HeightTolerance, "The character isn't on the platform.");
            Assert.Greater(_motor.Position.z, OnThePlatform.z, "The character should carry on from the platform.");
            Assert.Less(_motor.Position.z, OnThePlatform.z + 1.5f, "The character carried on from before the warp.");
        }

        IEnumerator CreateCharacterOnTheGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.transform.position = new Vector3(OnThePlatform.x, PlatformHeight - 0.5f, 0f);
            platform.transform.localScale = new Vector3(4f, 1f, 8f);
            _created.Add(platform);

            _locomotion = LocomotionTestCharacter.Create(
                new FakeLocomotionSettings(),
                new Vector3(0f, 1.05f, 0f),
                _created,
                motor: _testMotor);

            _motor = _locomotion.GetComponent<CharacterMotorScript>().Motor;

            yield return new WaitForSeconds(SettleTime);
            Assert.IsTrue(_motor.IsGrounded, "Setup failed: the character never landed on the ground.");
        }

        static void AssertNear(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "Wrong x.");
            Assert.AreEqual(expected.y, actual.y, HeightTolerance, "Wrong height.");
            Assert.AreEqual(expected.z, actual.z, PositionTolerance, "Wrong z.");
        }
    }
}
