using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The setup tools find the parts of a controller by their behaviours, so consumers can rename and rearrange them.
    public class NavigationAnimatorLayoutTests
    {
        AnimatorController _controller;

        [TearDown]
        public void TearDown()
        {
            if (_controller != null)
                Object.DestroyImmediate(_controller);
        }

        [Test]
        public void Finds_each_part_of_a_reference_shaped_controller()
        {
            var reference = CreateReferenceShaped();

            var layout = NavigationAnimatorLayout.Find(reference.Controller);

            AssertFindsEachPart(reference, layout);
            CollectionAssert.IsEmpty(layout.Problems, Describe(layout));
        }

        [Test]
        public void Finds_each_part_after_they_are_renamed()
        {
            var reference = CreateReferenceShaped();
            reference.Locomotion.name = "Ground";
            reference.Strafing.name = "Aiming";
            reference.Pivot.name = "Turns";
            reference.Landing.name = "Touchdowns";
            reference.Jumping.name = "Air";
            reference.Airborne.name = "In The Air";

            var layout = NavigationAnimatorLayout.Find(reference.Controller);

            AssertFindsEachPart(reference, layout);
            CollectionAssert.IsEmpty(layout.Problems, Describe(layout));
        }

        [Test]
        public void Finds_a_pivot_sub_state_machine_inside_another()
        {
            _controller = TestControllers.Empty();
            var actions = _controller.layers[0].stateMachine.AddStateMachine("Actions");
            var pivot = actions.AddStateMachine("Pivot");
            pivot.AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.AreSame(pivot, FoundPart.Of(layout.Pivot));
        }

        [Test]
        public void Finds_the_airborne_state_through_a_transition_to_its_sub_state_machine()
        {
            _controller = TestControllers.Empty();
            var root = _controller.layers[0].stateMachine;
            var locomotion = TestControllers.AddState(root, "Locomotion", CycleSyncState.Locomotion);
            var jumping = root.AddStateMachine("Jumping");
            var airborne = jumping.AddState("Airborne");
            jumping.defaultState = airborne;
            locomotion.AddTransition(jumping).AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jumping.Name);

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.AreSame(airborne, FoundPart.Of(layout.Airborne));
            Assert.AreSame(jumping, FoundPart.Of(layout.Jumping));
        }

        [Test]
        public void Reports_each_missing_part_of_an_empty_controller()
        {
            _controller = TestControllers.Empty();

            var layout = NavigationAnimatorLayout.Find(_controller);

            var missing = layout.Problems
                .Where(x => x.Kind == AnimatorLayoutProblemKind.Missing)
                .Select(x => x.Part);

            CollectionAssert.AreEquivalent(
                new[]
                {
                    AnimatorLayoutPart.Locomotion,
                    AnimatorLayoutPart.Strafing,
                    AnimatorLayoutPart.Pivot,
                    AnimatorLayoutPart.Landing
                },
                missing,
                Describe(layout));

            Assert.IsFalse(layout.Locomotion.HasSome());
            Assert.IsFalse(layout.Strafing.HasSome());
            Assert.IsFalse(layout.Pivot.HasSome());
            Assert.IsFalse(layout.Landing.HasSome());
            Assert.IsFalse(layout.Airborne.HasSome());
            Assert.IsFalse(layout.Jumping.HasSome());
        }

        [Test]
        public void Reports_a_missing_airborne_state_when_locomotion_has_no_transition_on_jumping()
        {
            _controller = TestControllers.Empty();
            TestControllers.AddState(_controller.layers[0].stateMachine, "Locomotion", CycleSyncState.Locomotion);

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.IsTrue(HasProblem(layout, AnimatorLayoutPart.Airborne, AnimatorLayoutProblemKind.Missing),
                Describe(layout));
        }

        [Test]
        public void Reports_a_missing_jumping_sub_state_machine_when_the_airborne_state_is_in_the_root()
        {
            _controller = TestControllers.Empty();
            var root = _controller.layers[0].stateMachine;
            var locomotion = TestControllers.AddState(root, "Locomotion", CycleSyncState.Locomotion);
            var airborne = root.AddState("Airborne");
            locomotion.AddTransition(airborne).AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Jumping.Name);

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.AreSame(airborne, FoundPart.Of(layout.Airborne));
            Assert.IsFalse(layout.Jumping.HasSome());
            Assert.IsTrue(HasProblem(layout, AnimatorLayoutPart.Jumping, AnimatorLayoutProblemKind.Missing),
                Describe(layout));
        }

        [Test]
        public void Reports_a_pivot_behaviour_on_a_state()
        {
            var reference = CreateReferenceShaped();
            reference.PivotState.AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(reference.Controller);

            Assert.IsTrue(
                HasProblem(layout, AnimatorLayoutPart.Pivot, AnimatorLayoutProblemKind.NotOnSubStateMachine),
                Describe(layout));
            Assert.AreSame(reference.Pivot, FoundPart.Of(layout.Pivot));
        }

        [Test]
        public void Reports_a_pivot_behaviour_on_the_layer_itself()
        {
            _controller = TestControllers.Empty();
            _controller.layers[0].stateMachine.AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.IsTrue(
                HasProblem(layout, AnimatorLayoutPart.Pivot, AnimatorLayoutProblemKind.NotOnSubStateMachine),
                Describe(layout));
            Assert.IsFalse(layout.Pivot.HasSome());
        }

        [Test]
        public void Reports_two_pivot_sub_state_machines_and_uses_the_first()
        {
            var reference = CreateReferenceShaped();
            reference.Root.AddStateMachine("More Pivots").AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(reference.Controller);

            Assert.IsTrue(HasProblem(layout, AnimatorLayoutPart.Pivot, AnimatorLayoutProblemKind.Duplicate),
                Describe(layout));
            Assert.AreSame(reference.Pivot, FoundPart.Of(layout.Pivot));
        }

        [Test]
        public void Reports_two_pivot_behaviours_on_one_sub_state_machine()
        {
            var reference = CreateReferenceShaped();
            reference.Pivot.AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(reference.Controller);

            Assert.IsTrue(HasProblem(layout, AnimatorLayoutPart.Pivot, AnimatorLayoutProblemKind.Duplicate),
                Describe(layout));
            Assert.AreSame(reference.Pivot, FoundPart.Of(layout.Pivot));
        }

        [Test]
        public void Reports_a_part_on_another_layer_than_locomotion()
        {
            _controller = TestControllers.Empty();
            TestControllers.AddState(_controller.layers[0].stateMachine, "Locomotion", CycleSyncState.Locomotion);
            _controller.AddLayer("Upper Body");
            _controller.layers[1].stateMachine.AddStateMachine("Pivot")
                .AddStateMachineBehaviour<PivotStateMachineBehaviour>();

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.AreEqual(0, layout.LayerIndex);
            Assert.IsTrue(HasProblem(layout, AnimatorLayoutPart.Pivot, AnimatorLayoutProblemKind.OnAnotherLayer),
                Describe(layout));
        }

        ReferenceShapedController CreateReferenceShaped()
        {
            var reference = TestControllers.ReferenceShaped();
            _controller = reference.Controller;
            return reference;
        }

        static void AssertFindsEachPart(ReferenceShapedController reference, NavigationAnimatorLayout layout)
        {
            Assert.AreEqual(0, layout.LayerIndex);
            Assert.AreSame(reference.Locomotion, FoundPart.Of(layout.Locomotion), "Locomotion");
            Assert.AreSame(reference.Strafing, FoundPart.Of(layout.Strafing), "Strafing");
            Assert.AreSame(reference.Pivot, FoundPart.Of(layout.Pivot), "Pivot");
            Assert.AreSame(reference.Landing, FoundPart.Of(layout.Landing), "Landing");
            Assert.AreSame(reference.Airborne, FoundPart.Of(layout.Airborne), "Airborne");
            Assert.AreSame(reference.Jumping, FoundPart.Of(layout.Jumping), "Jumping");
        }

        static bool HasProblem(NavigationAnimatorLayout layout, AnimatorLayoutPart part, AnimatorLayoutProblemKind kind) =>
            layout.Problems.Any(x => x.Part == part && x.Kind == kind);

        static string Describe(NavigationAnimatorLayout layout) =>
            "Problems: " + string.Join(" | ", layout.Problems.Select(x => $"{x.Part} {x.Kind}: {x.Message}"));
    }
}
