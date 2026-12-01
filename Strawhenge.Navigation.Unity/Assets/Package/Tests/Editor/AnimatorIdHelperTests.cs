using NUnit.Framework;
using System;
using System.Linq;
using UnityEditor.Animations;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor.Tests
{
    // A new ID is above every ID the controller's transitions use, wherever they are, and every ID an asset uses.
    public class AnimatorIdHelperTests
    {
        AnimatorController _controller;

        [SetUp]
        public void SetUp() => _controller = TestControllers.Empty();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_controller);

        [Test]
        public void Used_ids_come_from_each_kind_of_transition()
        {
            var root = _controller.layers[0].stateMachine;
            var first = root.AddState("First");
            var second = root.AddState("Second");
            var subStateMachine = root.AddStateMachine("Sub");
            subStateMachine.AddState("Inside");

            AddPivotId(first.AddTransition(second), 1);
            AddPivotId(root.AddAnyStateTransition(first), 2);
            AddPivotId(root.AddEntryTransition(first), 3);
            AddPivotId(root.AddStateMachineTransition(subStateMachine, first), 4);

            CollectionAssert.AreEquivalent(
                new[] { 1, 2, 3, 4 },
                AnimatorIdHelper.UsedIds(_controller, AnimatorParameters.PivotId));
        }

        [Test]
        public void Used_ids_come_from_nested_sub_state_machines()
        {
            var nested = _controller.layers[0].stateMachine.AddStateMachine("Outer").AddStateMachine("Inner");
            var from = nested.AddState("From");
            var to = nested.AddState("To");
            AddPivotId(from.AddTransition(to), 5);
            AddPivotId(nested.AddAnyStateTransition(to), 6);

            CollectionAssert.AreEquivalent(
                new[] { 5, 6 },
                AnimatorIdHelper.UsedIds(_controller, AnimatorParameters.PivotId));
        }

        [Test]
        public void Used_ids_come_from_every_layer()
        {
            _controller.AddLayer("Upper Body");
            AddPivotId(_controller.layers[0].stateMachine.AddAnyStateTransition(
                _controller.layers[0].stateMachine.AddState("Base")), 1);
            AddPivotId(_controller.layers[1].stateMachine.AddAnyStateTransition(
                _controller.layers[1].stateMachine.AddState("Upper")), 2);

            CollectionAssert.AreEquivalent(
                new[] { 1, 2 },
                AnimatorIdHelper.UsedIds(_controller, AnimatorParameters.PivotId));
        }

        [Test]
        public void Used_ids_leave_out_other_parameters()
        {
            var root = _controller.layers[0].stateMachine;
            var transition = root.AddAnyStateTransition(root.AddState("State"));
            transition.AddCondition(AnimatorConditionMode.Equals, 9, AnimatorParameters.LandingId.Name);
            AddPivotId(transition, 1);

            CollectionAssert.AreEquivalent(
                new[] { 1 },
                AnimatorIdHelper.UsedIds(_controller, AnimatorParameters.PivotId));
        }

        [Test]
        public void A_layer_without_states_has_no_used_ids()
        {
            Assert.IsNull(_controller.layers[0].stateMachine.defaultState, "Setup failed: the layer has a state.");

            CollectionAssert.IsEmpty(AnimatorIdHelper.UsedIds(_controller, AnimatorParameters.PivotId));
        }

        [Test]
        public void Next_id_is_above_every_used_id()
        {
            CollectionAssert.AreEqual(new[] { 8 }, AnimatorIdHelper.NextIds(new[] { 3, 7, 1 }));
        }

        [Test]
        public void Next_id_is_1_when_none_are_used()
        {
            CollectionAssert.AreEqual(new[] { 1 }, AnimatorIdHelper.NextIds(Enumerable.Empty<int>()));
        }

        [Test]
        public void Next_ids_for_a_pair_are_consecutive()
        {
            CollectionAssert.AreEqual(new[] { 4, 5 }, AnimatorIdHelper.NextIds(new[] { 3 }, count: 2));
        }

        [Test]
        public void Next_ids_need_a_count_of_at_least_1()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AnimatorIdHelper.NextIds(new[] { 3 }, count: 0));
        }

        static void AddPivotId(AnimatorTransitionBase transition, int id) =>
            transition.AddCondition(AnimatorConditionMode.Equals, id, AnimatorParameters.PivotId.Name);
    }
}
