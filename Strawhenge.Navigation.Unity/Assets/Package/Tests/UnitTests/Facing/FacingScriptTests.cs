using NUnit.Framework;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // FacingScript sets the facing target on whichever controllers the character has.
    public class FacingScriptTests
    {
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

        [UnityTest]
        public IEnumerator Set_gives_the_target_to_locomotion()
        {
            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), Vector3.zero, _created);
            var facing = locomotion.gameObject.AddComponent<FacingScript>();
            yield return null;

            facing.Set(new Vector3(10f, 0f, 0f));

            Assert.AreNotSame(FacingTarget.None, facing.Current);
            Assert.AreSame(facing.Current, locomotion.LocomotionController.FacingTarget);
        }

        [UnityTest]
        public IEnumerator Set_gives_the_target_to_destination()
        {
            var destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            var facing = destination.gameObject.AddComponent<FacingScript>();
            yield return null;

            facing.Set(() => new Vector3(10f, 0f, 0f));

            Assert.AreNotSame(FacingTarget.None, facing.Current);
            Assert.AreSame(facing.Current, destination.DestinationController.FacingTarget);
        }

        [UnityTest]
        public IEnumerator Clear_takes_the_target_away()
        {
            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), Vector3.zero, _created);
            var facing = locomotion.gameObject.AddComponent<FacingScript>();
            yield return null;
            facing.Set(new Vector3(10f, 0f, 0f));
            Assert.AreNotSame(
                FacingTarget.None,
                locomotion.LocomotionController.FacingTarget,
                "Setup failed: no target was set.");

            facing.Clear();

            Assert.AreSame(FacingTarget.None, facing.Current);
            Assert.AreSame(FacingTarget.None, locomotion.LocomotionController.FacingTarget);
        }

        [UnityTest]
        public IEnumerator Setting_a_null_transform_logs_an_error_and_clears_the_target()
        {
            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), Vector3.zero, _created);
            var facing = locomotion.gameObject.AddComponent<FacingScript>();
            var logger = new FakeLogger(expectErrors: true);
            facing.SetLogger(logger);
            yield return null;
            facing.Set(new Vector3(10f, 0f, 0f));

            facing.Set((Transform)null);

            Assert.AreEqual(1, logger.Errors.Count, "An error should be logged.");
            Assert.AreSame(FacingTarget.None, locomotion.LocomotionController.FacingTarget);
        }

        [UnityTest]
        public IEnumerator Setting_a_null_delegate_logs_an_error_and_clears_the_target()
        {
            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), Vector3.zero, _created);
            var facing = locomotion.gameObject.AddComponent<FacingScript>();
            var logger = new FakeLogger(expectErrors: true);
            facing.SetLogger(logger);
            yield return null;
            facing.Set(new Vector3(10f, 0f, 0f));

            facing.Set((System.Func<Vector3?>)null);

            Assert.AreEqual(1, logger.Errors.Count, "An error should be logged.");
            Assert.AreSame(FacingTarget.None, locomotion.LocomotionController.FacingTarget);
        }

        // Baseline for the two tests above: setting a target logs nothing.
        [UnityTest]
        public IEnumerator Setting_a_target_logs_nothing()
        {
            var locomotion = LocomotionTestCharacter.Create(new FakeLocomotionSettings(), Vector3.zero, _created);
            var facing = locomotion.gameObject.AddComponent<FacingScript>();
            var logger = new FakeLogger(expectErrors: true);
            facing.SetLogger(logger);
            yield return null;

            facing.Set(locomotion.transform);
            facing.Set(() => null);

            Assert.IsEmpty(logger.Messages);
        }

        [UnityTest]
        public IEnumerator Works_without_destination_or_locomotion()
        {
            var obj = new GameObject("Object");
            _created.Add(obj);
            var facing = obj.AddComponent<FacingScript>();
            yield return null;

            facing.Set(new Vector3(10f, 0f, 0f));

            Assert.AreNotSame(FacingTarget.None, facing.Current);
        }
    }
}
