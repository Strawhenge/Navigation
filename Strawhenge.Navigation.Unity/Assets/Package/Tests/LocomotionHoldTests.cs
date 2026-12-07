using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // A hold without gravity, with each real motor: whatever holds locomotion owns the character's height, so a
    // character lifted into the air stays there until the hold is released, then falls.
    [TestFixture(TestMotor.CharacterController)]
    [TestFixture(TestMotor.Rigidbody)]
    public class LocomotionHoldTests
    {
        const float SettleTime = 0.3f;
        const float HeightTolerance = 0.05f;
        const float Timeout = 5f;

        readonly List<Object> _created = new();
        readonly TestMotor _testMotor;
        LocomotionScript _locomotion;
        ICharacterMotor _motor;

        public LocomotionHoldTests(TestMotor testMotor)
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
        public IEnumerator Character_held_without_gravity_stays_in_the_air_until_released()
        {
            yield return CreateCharacterOnTheGround();
            var controller = _locomotion.LocomotionController;

            var hold = controller.Hold(useGravity: false);
            var lifted = _motor.Position + Vector3.up * 3f;
            controller.Warp(lifted);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(lifted.y, _motor.Position.y, HeightTolerance, "The held character dropped.");
            Assert.IsTrue(_locomotion.enabled, "Locomotion should stay on while held.");

            hold.Release();
            var elapsed = 0f;
            while (!_motor.IsGrounded && elapsed < Timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsTrue(_motor.IsGrounded, "The character should fall to the ground once released.");
            Assert.Less(_motor.Position.y, lifted.y - 2f, "The character should have dropped.");
        }

        IEnumerator CreateCharacterOnTheGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            _locomotion = LocomotionTestCharacter.Create(
                new FakeLocomotionSettings(),
                new Vector3(0f, 1.05f, 0f),
                _created,
                motor: _testMotor);

            _motor = _locomotion.GetComponent<CharacterMotorScript>().Motor;

            yield return new WaitForSeconds(SettleTime);
            Assert.IsTrue(_motor.IsGrounded, "Setup failed: the character never landed on the ground.");
        }
    }
}
