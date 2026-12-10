using NUnit.Framework;
using Strawhenge.Common.Unity.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // Common's ComponentRefHelper.EnsureHierarchyOrParentComponent, which Navigation's scripts use for references that
    // can be on a parent: it finds a component for a field that isn't set on the script's GameObject and its children,
    // else on its parents, nearest first, but never on a parent's other children (another character's).
    public class EnsureHierarchyOrParentComponentTests
    {
        const string FieldName = "_collider";
        const string NotSetWarning = "'_collider' not set - locating in hierarchy and parents.";
        const string NotFoundError = "'BoxCollider' not found in hierarchy or parents.";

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
        public void Keeps_a_reference_that_is_set_without_logging()
        {
            var self = Create("Self");
            self.AddComponent<BoxCollider>();
            var set = Create("Other").AddComponent<BoxCollider>();
            var logger = new FakeLogger();

            Assert.AreSame(set, Find(self, logger, set));
            Assert.IsEmpty(logger.Messages, "Nothing should be logged for a reference that's set.");
        }

        [Test]
        public void Warns_that_the_field_is_not_set()
        {
            var self = Create("Self");
            self.AddComponent<BoxCollider>();
            var logger = new FakeLogger();

            Find(self, logger);

            CollectionAssert.AreEqual(new[] { NotSetWarning }, logger.Warnings);
        }

        [Test]
        public void Finds_one_on_its_own_GameObject()
        {
            var self = Create("Self");
            var collider = self.AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        [Test]
        public void Finds_one_on_a_child()
        {
            var self = Create("Self");
            var collider = Create("Child", self).AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        [Test]
        public void Finds_one_on_an_inactive_child()
        {
            var self = Create("Self");
            var child = Create("Child", self);
            var collider = child.AddComponent<BoxCollider>();
            child.SetActive(false);

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        [Test]
        public void Finds_one_on_a_parent()
        {
            var root = Create("Root");
            var collider = root.AddComponent<BoxCollider>();
            var self = Create("Self", Create("Middle", root));

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        [Test]
        public void Finds_the_nearest_parents()
        {
            var root = Create("Root");
            root.AddComponent<BoxCollider>();
            var middle = Create("Middle", root);
            var collider = middle.AddComponent<BoxCollider>();
            var self = Create("Self", middle);

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        [Test]
        public void Prefers_its_own_hierarchy_to_its_parents()
        {
            var root = Create("Root");
            root.AddComponent<BoxCollider>();
            var self = Create("Self", root);
            var collider = Create("Child", self).AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self, new FakeLogger()));
        }

        // Characters under a shared container: B's script mustn't be given A's component. Finds_one_on_a_parent is
        // the baseline.
        [Test]
        public void Does_not_search_a_parents_other_children()
        {
            var container = Create("Container");
            Create("Character A", container).AddComponent<BoxCollider>();
            var self = Create("Navigation", Create("Character B", container));
            var logger = new FakeLogger(expectErrors: true);

            Assert.IsNull(Find(self, logger));
            CollectionAssert.AreEqual(new[] { NotFoundError }, logger.Errors);
        }

        static BoxCollider Find(GameObject self, FakeLogger logger, BoxCollider set = null)
        {
            var collider = set;
            var context = self.AddComponent<FakeScript>();
            ComponentRefHelper.EnsureHierarchyOrParentComponent(ref collider, FieldName, context, logger);
            return collider;
        }

        GameObject Create(string name, GameObject parent = null)
        {
            var obj = new GameObject(name);
            _created.Add(obj);

            if (parent != null)
                obj.transform.SetParent(parent.transform, worldPositionStays: false);

            return obj;
        }
    }
}
