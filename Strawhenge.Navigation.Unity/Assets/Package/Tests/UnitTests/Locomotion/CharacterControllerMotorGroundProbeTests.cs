using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The CharacterController motor looks for ground itself until its first move (and whenever something else has
    // moved the character since), on the layers the character's own layer collides with. It keeps that mask, so
    // these check it still follows a change of layer.
    public class CharacterControllerMotorGroundProbeTests
    {
        const int CharacterLayer = 30;
        const int LayerIgnoringTheGround = 31;
        const int GroundLayer = 0;

        readonly List<Object> _created = new();
        GameObject _character;
        ICharacterMotor _motor;

        [SetUp]
        public void SetUp()
        {
            Physics.IgnoreLayerCollision(LayerIgnoringTheGround, GroundLayer, true);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.layer = GroundLayer;
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            _created.Add(ground);

            _character = new GameObject("Character");
            _character.SetActive(false);
            _character.layer = CharacterLayer;
            _character.transform.position = new Vector3(0f, 0.01f, 0f);
            _created.Add(_character);

            var characterController = _character.AddComponent<CharacterController>();
            characterController.height = 2f;
            characterController.radius = 0.4f;
            characterController.center = new Vector3(0f, 1f, 0f);

            _motor = _character.AddComponent<CharacterControllerMotorScript>().Motor;
            _character.SetActive(true);

            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Physics.IgnoreLayerCollision(LayerIgnoringTheGround, GroundLayer, false);

            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [Test]
        public void Ground_is_found_on_a_layer_the_character_collides_with()
        {
            Assert.IsTrue(_motor.IsGrounded);
        }

        [Test]
        public void Ground_is_not_found_once_the_character_is_moved_to_a_layer_that_ignores_it()
        {
            Assert.IsTrue(_motor.IsGrounded, "Setup failed: the ground should be found on the first layer.");

            _character.layer = LayerIgnoringTheGround;

            Assert.IsFalse(_motor.IsGrounded);
        }

        [Test]
        public void Ground_is_found_again_once_the_character_is_moved_back()
        {
            _character.layer = LayerIgnoringTheGround;
            Assert.IsFalse(_motor.IsGrounded, "Setup failed: the ground should be ignored on the second layer.");

            _character.layer = CharacterLayer;

            Assert.IsTrue(_motor.IsGrounded);
        }
    }
}
