using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity
{
    // The character's root as the package knows it: the GameObject its motor or NavMeshAgent is on, which is the
    // transform that moves. Found from a script on that GameObject or on a child of it.
    static class CharacterRoot
    {
        // Null when neither is on from's GameObject or its parents.
        internal static Transform Find(Component from)
        {
            var motor = from.GetComponentInParent<CharacterMotorScript>();
            if (motor != null)
                return motor.transform;

            var navMeshAgent = from.GetComponentInParent<NavMeshAgent>();
            return navMeshAgent != null ? navMeshAgent.transform : null;
        }
    }
}
