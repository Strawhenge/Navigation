using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    // TODO: move to Common's ComponentRefHelper, then call it from there and delete this. Its signature and
    // messages follow ComponentRefHelper's (Debug.Log*, not an ILogger) so the move is a rename at each call site.
    static class ParentComponentRefHelper
    {
        // Finds a component for a field that isn't set: on the context's GameObject and its children (active first,
        // then inactive), else on its parents, nearest first. Each parent's own GameObject only: never a parent's
        // other children. So a script on a character's child finds the motor or NavMeshAgent on the character's
        // root, but never another character's when characters share a container, as EnsureRootHierarchyComponent
        // can (it searches everything under transform.root, which is then the container).
        internal static void EnsureParentComponent<T>(ref T component, string fieldName, MonoBehaviour context)
            where T : Component
        {
            if (component != null)
                return;

            Debug.LogWarning($"'{fieldName}' not set - locating in hierarchy and parents.", context);

            component = context.GetComponentInChildren<T>();

            if (component == null)
                component = context.GetComponentInChildren<T>(includeInactive: true);

            if (component == null)
                component = FindInParents<T>(context.transform);

            if (component != null)
                return;

            Debug.LogError($"'{typeof(T).Name}' not found in hierarchy or parents.", context);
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
