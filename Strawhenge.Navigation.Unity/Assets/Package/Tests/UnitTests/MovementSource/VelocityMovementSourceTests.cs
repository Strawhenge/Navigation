using NUnit.Framework;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.MovementSource.Velocity;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // VelocityMovementSource on its own, and through VelocityMovementSourceScript in a MovementSourceManagerScript,
    // which follows it while it's the first active source.
    public class VelocityMovementSourceTests
    {
        static readonly Vector3 Velocity = new(1f, 0f, 2f);
        static readonly Vector3 OtherVelocity = new(0f, 0f, 3f);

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

        [Test]
        public void Reports_its_velocity_only_while_active()
        {
            var source = new VelocityMovementSource(() => Velocity);
            Assert.IsFalse(source.IsActive, "A source should start inactive.");
            Assert.AreEqual(Vector3.zero, source.CurrentVelocity, "An inactive source should report no velocity.");

            source.Activate();
            Assert.IsTrue(source.IsActive);
            Assert.AreEqual(Velocity, source.CurrentVelocity);

            source.Deactivate();
            Assert.AreEqual(Vector3.zero, source.CurrentVelocity, "A deactivated source should report no velocity.");
        }

        [Test]
        public void Does_not_strafe_by_default()
        {
            var source = new VelocityMovementSource(() => Velocity);

            source.Activate();

            Assert.IsFalse(source.IsStrafing);
        }

        [Test]
        public void Reports_strafing_only_while_active()
        {
            var source = new VelocityMovementSource(() => Velocity, () => true);
            Assert.IsFalse(source.IsStrafing, "An inactive source shouldn't report strafing.");

            source.Activate();
            Assert.IsTrue(source.IsStrafing);

            source.Deactivate();
            Assert.IsFalse(source.IsStrafing, "A deactivated source shouldn't report strafing.");
        }

        [Test]
        public void Manager_follows_the_scripts_strafing_as_it_changes()
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            var velocitySource = character.AddComponent<FakeVelocityMovementSourceScript>();
            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(velocitySource);
            character.SetActive(true);

            velocitySource.Begin();
            Assert.IsFalse(manager.Strafe, "Setup failed: the source shouldn't be strafing yet.");

            velocitySource.Strafe = true;
            Assert.IsTrue(manager.Strafe, "The manager should follow the script's strafing.");

            velocitySource.Strafe = false;
            Assert.IsFalse(manager.Strafe, "The manager should follow the script's strafing back.");
        }

        [Test]
        public void Raises_IsActiveChanged_only_when_it_changes()
        {
            var source = new VelocityMovementSource(() => Velocity);
            var changes = new List<bool>();
            source.IsActiveChanged += changes.Add;

            source.Activate();
            source.Activate();
            source.Deactivate();
            source.Deactivate();

            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        [Test]
        public void Manager_follows_it_while_active_and_goes_back_after()
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            var velocitySource = character.AddComponent<FakeVelocityMovementSourceScript>();
            velocitySource.CurrentVelocity = Velocity;

            var other = character.AddComponent<FakeMovementSourceScript>();
            other.Source.IsActive = true;
            other.Source.CurrentVelocity = OtherVelocity;

            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(velocitySource, other);
            character.SetActive(true);

            var changes = 0;
            manager.ActiveSourceChanged += () => changes++;
            Assert.AreEqual(OtherVelocity, manager.CurrentVelocity, "Setup failed: the other source should be active.");

            velocitySource.Begin();
            Assert.AreEqual(Velocity, manager.CurrentVelocity, "The manager should follow the velocity source.");

            velocitySource.End();
            Assert.AreEqual(OtherVelocity, manager.CurrentVelocity, "The manager should go back to the other source.");
            Assert.AreEqual(2, changes, "The active source should change twice.");
        }
    }
}