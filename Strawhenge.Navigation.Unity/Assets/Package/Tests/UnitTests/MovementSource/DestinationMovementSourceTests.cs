using NUnit.Framework;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.MovementSource.Destination;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The destination movement source is inactive while its trip is paused, so MovementSourceManagerScript picks
    // whatever else is moving the character, and the animation sync follows that.
    public class DestinationMovementSourceTests
    {
        static readonly Vector3 Destination = new(10f, 0f, 0f);

        readonly List<Object> _created = new();
        readonly List<bool> _isActiveChanges = new();

        NavMeshDataInstance _navMesh;
        DestinationScript _destination;
        DestinationMovementSource _source;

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
            _isActiveChanges.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Is_inactive_while_the_trip_is_paused()
        {
            yield return Create();
            GoTo();
            Assert.IsTrue(_source.IsActive, "Setup failed: the source should be active on a trip.");
            CollectionAssert.AreEqual(new[] { true }, _isActiveChanges, "Setup failed: activating should be reported.");

            var pause = _destination.DestinationController.Pause();

            Assert.IsFalse(_source.IsActive, "The source should be inactive while paused.");
            CollectionAssert.AreEqual(new[] { true, false }, _isActiveChanges);

            pause.Release();

            Assert.IsTrue(_source.IsActive, "The source should be active again once resumed.");
            CollectionAssert.AreEqual(new[] { true, false, true }, _isActiveChanges);
        }

        [UnityTest]
        public IEnumerator Trip_requested_while_a_pause_is_held_is_inactive_until_it_is_released()
        {
            yield return Create();
            var pause = _destination.DestinationController.Pause();

            GoTo();

            Assert.IsFalse(_source.IsActive, "A trip starting paused shouldn't make the source active.");
            CollectionAssert.IsEmpty(_isActiveChanges, "Nothing changed for the source.");

            pause.Release();

            Assert.IsTrue(_source.IsActive);
            CollectionAssert.AreEqual(new[] { true }, _isActiveChanges);
        }

        [UnityTest]
        public IEnumerator Pause_while_idle_changes_nothing()
        {
            yield return Create();

            var pause = _destination.DestinationController.Pause();
            pause.Release();

            Assert.IsFalse(_source.IsActive);
            CollectionAssert.IsEmpty(_isActiveChanges);
        }

        [UnityTest]
        public IEnumerator Cancel_while_paused_reports_nothing_more()
        {
            yield return Create();
            GoTo();
            _destination.DestinationController.Pause();

            _destination.DestinationController.Cancel();

            Assert.IsFalse(_source.IsActive);
            CollectionAssert.AreEqual(new[] { true, false }, _isActiveChanges,
                "Already inactive while paused: ending the trip changes nothing for the source.");
        }

        // Through MovementSourceManagerScript, as in a scene: the destination source first, then one standing in
        // for Locomotion, always active (strafing, so the manager's Strafe says which source it's following).
        [UnityTest]
        public IEnumerator Manager_follows_the_other_source_while_the_trip_is_paused()
        {
            yield return Create();

            var manager = CreateManager(out var other);
            yield return null;
            Assert.IsTrue(manager.Strafe, "Setup failed: with no trip, the manager should follow the other source.");

            GoTo();
            Assert.IsFalse(manager.Strafe, "Setup failed: on a trip, the manager should follow the destination source.");

            var pause = _destination.DestinationController.Pause();
            Assert.IsTrue(manager.Strafe, "While paused, the manager should follow the other source.");

            pause.Release();
            Assert.IsFalse(manager.Strafe, "Once resumed, the manager should follow the destination source again.");
            Assert.IsTrue(other.Source.IsActive);
        }

        MovementSourceManagerScript CreateManager(out FakeMovementSourceScript other)
        {
            var obj = new GameObject("Movement Sources");
            obj.SetActive(false);
            _created.Add(obj);

            var destinationSource = obj.AddComponent<DestinationMovementSourceScript>();
            destinationSource.SetDestination(_destination);

            other = obj.AddComponent<FakeMovementSourceScript>();
            other.Source.IsActive = true;
            other.Source.IsStrafing = true;

            var manager = obj.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(destinationSource, other);

            obj.SetActive(true);
            return manager;
        }

        void GoTo() =>
            _destination.DestinationController.GoTo(DestinationArgs.GoToExactly(Destination).WithSpeed(3f).Build());

        IEnumerator Create()
        {
            _navMesh = TestNavMesh.Build(_created, TestNavMesh.Box(Vector3.zero, new Vector2(40f, 40f)));
            _destination = DestinationTestCharacter.Create(Vector3.zero, _created);
            _source = new DestinationMovementSource(_destination.DestinationController);
            _source.IsActiveChanged += _isActiveChanges.Add;
            yield return null;
        }
    }
}
