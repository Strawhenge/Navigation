using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController;
using Strawhenge.Navigation.Unity.Restrictions;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Helpers
{
    static class NpcTestCharacter
    {
        // Builds a character with both Destination and Locomotion, switched by LocomotionToggleScript, as an NPC
        // has them: a CharacterController motor and LocomotionScript (no input), and a NavMeshAgent and
        // DestinationScript. The capsule is 2 m tall and centred on the transform, and the agent's base offset puts
        // the transform 1 m above the NavMesh, so both stand the character on the ground. Built inactive and set up
        // in full before Awake runs. Adds it to created for tear-down. With restrictions, a MovementRestrictionsScript
        // the toggle reads; with an Animator too, one on the character (an empty controller) for holds to turn root
        // motion on.
        public static LocomotionToggleScript Create(
            Vector3 position,
            ICollection<Object> created,
            bool restrictions = false,
            bool animator = false)
        {
            var character = new GameObject("NPC");
            character.SetActive(false);
            character.transform.position = position;
            created.Add(character);

            // Adds the CharacterController it requires.
            var motor = character.AddComponent<CharacterControllerMotorScript>();

            var locomotion = character.AddComponent<LocomotionScript>();
            locomotion.SetMotor(motor);
            locomotion.SetSettings(new FakeLocomotionSettings());
            locomotion.SetLogger(new FakeLogger());

            // Starts disabled, as Destination keeps it while idle.
            var navMeshAgent = character.AddComponent<NavMeshAgent>();
            navMeshAgent.baseOffset = 1f;
            navMeshAgent.enabled = false;

            var destination = character.AddComponent<DestinationScript>();
            destination.SetNavMeshAgent(navMeshAgent);
            destination.SetModes(new FakeNavMeshAgentModes(NavMesh.AllAreas, NavMesh.AllAreas));
            destination.SetSettings(DefaultDestinationSettings.Instance);
            destination.SetLogger(new FakeLogger());

            var toggle = character.AddComponent<LocomotionToggleScript>();
            toggle.SetLocomotion(locomotion);
            toggle.SetDestination(destination);

            if (restrictions)
            {
                var restrictionsScript = character.AddComponent<MovementRestrictionsScript>();
                restrictionsScript.SetLocomotion(locomotion);
                restrictionsScript.SetDestination(destination);
                restrictionsScript.SetLogger(new FakeLogger());
                toggle.SetRestrictions(restrictionsScript);

                if (animator)
                {
                    var animatorComponent = character.AddComponent<Animator>();
                    animatorComponent.runtimeAnimatorController = TestAnimatorController.Create();
                    created.Add(animatorComponent.runtimeAnimatorController);
                    restrictionsScript.SetAnimator(animatorComponent);
                }
            }

            character.SetActive(true);
            return toggle;
        }
    }
}
