using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The Locomotion and Strafing states keep each other's cycles in step through CycleSyncStateMachineBehaviour,
    // so switching strafe on or off carries on with the same foot landing. The Animator plays
    // TestAnimatorController's one state, and the tests call the behaviour themselves with its state at the start
    // of its cycle, so its own cycle is its own cycle offset parameter.
    public class CycleSyncTests
    {
        const float Tolerance = 0.0001f;

        readonly List<Object> _created = new();

        Animator _animator;
        CycleSyncStateMachineBehaviour _behaviour;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var character = new GameObject("Character");
            _created.Add(character);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.Create();
            _created.Add(_animator.runtimeAnimatorController);

            _behaviour = ScriptableObject.CreateInstance<CycleSyncStateMachineBehaviour>();
            _created.Add(_behaviour);

            yield return null;
        }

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
        public void Locomotion_sets_the_strafe_cycle_offset_from_its_own_cycle_and_the_shift()
        {
            SetFloat(AnimatorParameters.LocomotionCycleOffset, 0.4f);
            _behaviour.Set(CycleSyncState.Locomotion, phaseShift: -0.27f);

            Update();

            Assert.AreEqual(0.13f, GetFloat(AnimatorParameters.StrafeCycleOffset), Tolerance);
        }

        [Test]
        public void Strafing_sets_the_locomotion_cycle_offset_from_its_own_cycle_and_the_shift()
        {
            SetFloat(AnimatorParameters.StrafeCycleOffset, 0.4f);
            _behaviour.Set(CycleSyncState.Strafing, phaseShift: 0.27f);

            Update();

            Assert.AreEqual(0.67f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        [Test]
        public void Cycle_offset_wraps_round_past_the_end_of_the_cycle()
        {
            SetFloat(AnimatorParameters.StrafeCycleOffset, 0.9f);
            _behaviour.Set(CycleSyncState.Strafing, phaseShift: 0.27f);

            Update();

            Assert.AreEqual(0.17f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        [Test]
        public void Cycle_offset_wraps_round_before_the_start_of_the_cycle()
        {
            SetFloat(AnimatorParameters.LocomotionCycleOffset, 0.1f);
            _behaviour.Set(CycleSyncState.Locomotion, phaseShift: -0.27f);

            Update();

            Assert.AreEqual(0.83f, GetFloat(AnimatorParameters.StrafeCycleOffset), Tolerance);
        }

        // Its own offset is only read: the other state's is the one it sets.
        [Test]
        public void Own_cycle_offset_is_left_as_it_was()
        {
            SetFloat(AnimatorParameters.LocomotionCycleOffset, 0.4f);
            _behaviour.Set(CycleSyncState.Locomotion, phaseShift: -0.27f);

            Update();

            Assert.AreEqual(0.4f, GetFloat(AnimatorParameters.LocomotionCycleOffset), Tolerance);
        }

        void Update() => _behaviour.OnStateUpdate(_animator, default, 0);

        void SetFloat(Strawhenge.Common.Unity.Animation.AnimatorParameter parameter, float value) =>
            _animator.SetFloat(parameter.Id, value);

        float GetFloat(Strawhenge.Common.Unity.Animation.AnimatorParameter parameter) => _animator.GetFloat(parameter.Id);
    }
}
