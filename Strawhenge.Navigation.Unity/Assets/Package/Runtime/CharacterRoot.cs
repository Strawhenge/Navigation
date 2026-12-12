using FunctionalUtilities;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using UnityEngine;
using UnityEngine.AI;

namespace Strawhenge.Navigation.Unity
{
    // The character's root as the package knows it: the GameObject its motor or NavMeshAgent is on, which is the
    // transform that moves. Found from a script on that GameObject or on a child of it.
    static class CharacterRoot
    {
        // The motor's or NavMeshAgent's transform, if either is on from's GameObject or its parents.
        internal static Maybe<Transform> Find(Component from)
        {
            var motor = from.GetComponentInParent<CharacterMotorScript>();
            if (motor != null)
                return motor.transform;

            var navMeshAgent = from.GetComponentInParent<NavMeshAgent>();
            return navMeshAgent != null ? navMeshAgent.transform : Maybe.None<Transform>();
        }
    }
}
