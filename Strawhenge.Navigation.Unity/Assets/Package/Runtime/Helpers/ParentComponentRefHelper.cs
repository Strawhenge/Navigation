using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity
{
    // TODO: move to Common's ComponentRefHelper, then call it from there and delete this.
    static class ParentComponentRefHelper
    {
        // Finds a component for a field that isn't set: on searchFrom's GameObject and its children (active first,
        // then inactive), else on its parents, nearest first. Each parent's own GameObject only: never a parent's
        // other children. So a script on a character's child finds the motor or NavMeshAgent on the character's
        // root, but never another character's when characters share a container, as EnsureRootHierarchyComponent
        // can (it searches everything under transform.root, which is then the container). Warns through logger
        // when the field isn't set, and logs an error when nothing is found.
        internal static void EnsureParentComponent<T>(
            ref T component,
            string fieldName,
            Component searchFrom,
            ILogger logger)
            where T : Component
        {
            if (component != null)
                return;

            logger.LogWarning($"'{fieldName}' not set - locating in hierarchy and parents.");

            component = searchFrom.GetComponentInChildren<T>();

            if (component == null)
                component = searchFrom.GetComponentInChildren<T>(includeInactive: true);

            if (component == null)
                component = FindInParents<T>(searchFrom.transform);

            if (component != null)
                return;

            logger.LogError($"'{typeof(T).Name}' not found in hierarchy or parents.");
        }

        static T FindInParents<T>(Transform transform) where T : Component
        {
            for (var parent = transform.parent; parent != null; parent = parent.parent)
            {
                if (parent.TryGetComponent(out T component))
                    return component;
            }

            return null;
        }
    }
}
