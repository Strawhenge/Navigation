using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // ParentComponentRefHelper.EnsureParentComponent finds a component for a field that isn't set: on the script's
    // GameObject and its children, else on its parents, nearest first, but never on a parent's other children.
    public class ParentComponentRefHelperTests
    {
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
        public void Keeps_a_reference_that_is_set()
        {
            var self = Create("Self");
            self.AddComponent<BoxCollider>();
            var set = Create("Other").AddComponent<BoxCollider>();

            Assert.AreSame(set, Find(self, set));
        }

        [Test]
        public void Finds_one_on_its_own_GameObject()
        {
            var self = Create("Self");
            var collider = self.AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self));
        }

        [Test]
        public void Finds_one_on_a_child()
        {
            var self = Create("Self");
            var collider = Create("Child", self).AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self));
        }

        [Test]
        public void Finds_one_on_an_inactive_child()
        {
            var self = Create("Self");
            var child = Create("Child", self);
            var collider = child.AddComponent<BoxCollider>();
            child.SetActive(false);

            Assert.AreSame(collider, Find(self));
        }

        [Test]
        public void Finds_one_on_a_parent()
        {
            var root = Create("Root");
            var collider = root.AddComponent<BoxCollider>();
            var self = Create("Self", Create("Middle", root));

            Assert.AreSame(collider, Find(self));
        }

        [Test]
        public void Finds_the_nearest_parents()
        {
            var root = Create("Root");
            root.AddComponent<BoxCollider>();
            var middle = Create("Middle", root);
            var collider = middle.AddComponent<BoxCollider>();
            var self = Create("Self", middle);

            Assert.AreSame(collider, Find(self));
        }

        [Test]
        public void Prefers_its_own_hierarchy_to_its_parents()
        {
            var root = Create("Root");
            root.AddComponent<BoxCollider>();
            var self = Create("Self", root);
            var collider = Create("Child", self).AddComponent<BoxCollider>();

            Assert.AreSame(collider, Find(self));
        }

        // Characters under a shared container: B's script mustn't be given A's component. Finds_one_on_a_parent is
        // the baseline.
        [Test]
        public void Does_not_search_a_parents_other_children()
        {
            var container = Create("Container");
            Create("Character A", container).AddComponent<BoxCollider>();
            var self = Create("Navigation", Create("Character B", container));

            LogAssert.Expect(LogType.Error, NotFoundError);
            Assert.IsNull(Find(self));
        }

        static BoxCollider Find(GameObject self, BoxCollider set = null)
        {
            var collider = set;
            var script = self.AddComponent<LookupTestScript>();
            ParentComponentRefHelper.EnsureParentComponent(ref collider, "_collider", script);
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
