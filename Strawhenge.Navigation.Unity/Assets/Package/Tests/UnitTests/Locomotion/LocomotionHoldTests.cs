using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.RootMotion;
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
    // Holds with each real motor, with root motion fed straight to the motor (as RootMotionRelayScript does). With
    // gravity, root motion moves and turns the character and gravity owns its height; without, root motion owns it
    // all, and a character lifted into the air stays there until the hold is released.
    [TestFixture(TestMotor.CharacterController)]
    [TestFixture(TestMotor.Rigidbody)]
    public class LocomotionHoldTests
    {
        const float SettleTime = 0.3f;
        const float HeightTolerance = 0.05f;
        const float Timeout = 5f;
        const float PlatformEdge = 1f;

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

        [UnityTest]
        public IEnumerator Character_held_with_gravity_stays_on_the_ground()
        {
            yield return CreateCharacterOnTheGround();
            var groundedAt = _motor.Position.y;

            _locomotion.LocomotionController.Hold();
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(_motor.IsGrounded, "The held character should stay grounded.");
            Assert.AreEqual(groundedAt, _motor.Position.y, HeightTolerance);
        }

        // Root motion carries the character off a platform 3 m up: it carries on across, and gravity drops it.
        [UnityTest]
        public IEnumerator Character_held_with_gravity_is_moved_off_a_ledge_by_root_motion_and_falls()
        {
            yield return CreateCharacterOnTheGround(onPlatform: true);
            var startY = _motor.Position.y;

            _locomotion.LocomotionController.Hold();
            yield return ApplyRootMotion(new Vector3(3f, 0f, 0f), seconds: 1.5f);
            yield return new WaitForSeconds(1f);

            Assert.Greater(_motor.Position.x, PlatformEdge + 1f, "Root motion should carry the character off the platform.");
            Assert.Less(_motor.Position.y, startY - 2f, "Gravity should drop the character to the ground.");
            Assert.IsTrue(_motor.IsGrounded, "The character should land on the ground.");
        }

        [UnityTest]
        public IEnumerator Root_motion_height_is_left_to_gravity_while_held_with_gravity()
        {
            yield return CreateCharacterOnTheGround();
            var groundedAt = _motor.Position.y;

            _locomotion.LocomotionController.Hold();
            yield return new WaitForSeconds(0.1f);
            yield return ApplyRootMotion(Vector3.up * 2f, seconds: 0.5f);

            Assert.AreEqual(groundedAt, _motor.Position.y, HeightTolerance, "Root motion lifted the character.");
        }

        [UnityTest]
        public IEnumerator Root_motion_height_is_followed_while_held_without_gravity()
        {
            yield return CreateCharacterOnTheGround();
            var groundedAt = _motor.Position.y;

            _locomotion.LocomotionController.Hold(useGravity: false);
            yield return new WaitForSeconds(0.1f);
            yield return ApplyRootMotion(Vector3.up * 2f, seconds: 0.5f);

            Assert.AreEqual(groundedAt + 1f, _motor.Position.y, 0.15f, "Root motion should lift the character 1 m.");
        }

        // As RootMotionRelayScript would, every frame for the given time, at the given velocity.
        IEnumerator ApplyRootMotion(Vector3 velocity, float seconds)
        {
            var handler = (IRootMotionHandler)_motor;
            var elapsed = 0f;

            while (elapsed < seconds)
            {
                yield return null;
                var deltaTime = Mathf.Min(Time.deltaTime, seconds - elapsed);
                elapsed += Time.deltaTime;
                Assert.IsTrue(handler.TryApplyRootMotion(velocity * deltaTime, Quaternion.identity),
                    "The motor should take root motion while locomotion is on.");
            }
        }

        IEnumerator CreateCharacterOnTheGround(bool onPlatform = false)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10, 1, 10); // 100 m x 100 m at y = 0
            _created.Add(ground);

            var startY = 1.05f;

            if (onPlatform)
            {
                // Top at 3 m, ending at x = PlatformEdge.
                var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.transform.position = new Vector3(PlatformEdge - 5f, 2.5f, 0f);
                platform.transform.localScale = new Vector3(10f, 1f, 4f);
                _created.Add(platform);
                startY += 3f;
            }

            _locomotion = LocomotionTestCharacter.Create(
                new FakeLocomotionSettings(),
                new Vector3(0f, startY, 0f),
                _created,
                motor: _testMotor);

            _motor = _locomotion.GetComponent<CharacterMotorScript>().Motor;

            yield return new WaitForSeconds(SettleTime);
            Assert.IsTrue(_motor.IsGrounded, "Setup failed: the character never landed on the ground.");
        }
    }
}
