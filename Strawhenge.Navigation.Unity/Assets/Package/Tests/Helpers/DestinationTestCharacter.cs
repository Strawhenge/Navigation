using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Helpers
{
    static class DestinationTestCharacter
    {
        // Builds a character with a NavMeshAgent and DestinationScript. It is built inactive and set up in
        // full before Awake runs, so Awake doesn't log the "not set" warnings meant for scene setup. Every
        // area is walkable in both modes, and the destination settings are the defaults. With obstacle, it
        // also has a non-carving NavMeshObstacle standing in for the agent while it's off. Adds it to
        // created for tear-down. With agentEnabled, the NavMeshAgent starts out enabled, as a prefab can leave it.
        public static DestinationScript Create(Vector3 position, ICollection<Object> created, bool obstacle = false, bool agentEnabled = false)
        {
            var character = new GameObject($"Character {created.Count}");
            character.SetActive(false);
            character.transform.position = position;
            created.Add(character);

            // Starts disabled, as it's kept while idle; Preparing enables it.
            var navMeshAgent = character.AddComponent<NavMeshAgent>();
            navMeshAgent.baseOffset = 0;
            navMeshAgent.enabled = agentEnabled;

            var destination = character.AddComponent<DestinationScript>();
            destination.SetNavMeshAgent(navMeshAgent);

            if (obstacle)
            {
                var navMeshObstacle = character.AddComponent<NavMeshObstacle>();
                navMeshObstacle.shape = NavMeshObstacleShape.Capsule;
                navMeshObstacle.carving = false;

                // Unity warns when an agent and an obstacle are both on, so one starts off with an agent that's on.
                navMeshObstacle.enabled = !agentEnabled;
                destination.SetNavMeshObstacle(navMeshObstacle);
            }
            destination.SetModes(new FakeNavMeshAgentModes(NavMesh.AllAreas, NavMesh.AllAreas));
            destination.SetSettings(DefaultDestinationSettings.Instance);
            destination.SetLogger(new FakeLogger());

            character.SetActive(true);
            return destination;
        }
    }
}
