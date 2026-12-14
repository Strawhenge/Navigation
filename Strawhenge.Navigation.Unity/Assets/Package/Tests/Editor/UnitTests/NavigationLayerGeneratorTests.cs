using FunctionalUtilities;
using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The navigation layer is built into a layer of an existing controller: a new one, or one cleared first.
    public class NavigationLayerGeneratorTests
    {
        readonly List<Object> _created = new();
        AnimatorController _controller;

        [SetUp]
        public void SetUp()
        {
            _controller = Track(new AnimatorController { name = "Generated" });
            _controller.AddLayer("Base Layer");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void The_checker_finds_nothing_wrong_with_a_controller_built_with_every_clip()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());

            var findings = Check();

            CollectionAssert.IsEmpty(findings, Describe(findings));
        }

        [Test]
        public void Without_clips_the_checker_only_finds_the_empty_motions()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, new NavigationLayerArgs());

            var findings = Check();

            Assert.IsNotEmpty(findings, "Expected the empty motions to be reported.");
            Assert.IsTrue(findings.All(x => x.Kind == CheckFindingKind.MissingMotion), Describe(findings));
        }

        [Test]
        public void Builds_every_part_the_setup_tools_look_for()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());

            var layout = NavigationAnimatorLayout.Find(_controller);

            Assert.AreEqual(NavigationLayerGenerator.LocomotionName, NameOf(layout.Locomotion));
            Assert.AreEqual(NavigationLayerGenerator.StrafingName, NameOf(layout.Strafing));
            Assert.AreEqual(NavigationLayerGenerator.PivotName, NameOf(layout.Pivot));
            Assert.AreEqual(NavigationLayerGenerator.LandingName, NameOf(layout.Landing));
            Assert.AreEqual(NavigationLayerGenerator.AirborneName, NameOf(layout.Airborne));
            Assert.AreEqual(NavigationLayerGenerator.JumpingName, NameOf(layout.Jumping));
            Assert.AreSame(FoundPart.Of(layout.Locomotion), _controller.layers[0].stateMachine.defaultState);
        }

        [Test]
        public void Adds_every_parameter()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, new NavigationLayerArgs());

            foreach (var expected in AnimatorParameterContract.Parameters)
            {
                var parameter = Array.Find(_controller.parameters, x => x.name == expected.Name);
                Assert.IsNotNull(parameter, expected.Name);
                Assert.AreEqual(expected.Type, parameter.type, expected.Name);
            }
        }

        [Test]
        public void Locomotion_blends_the_clips_at_their_gaits()
        {
            var args = ArgsWithEveryClip();
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = TreeOf(NavigationLayerGenerator.LocomotionName).children;

            CollectionAssert.AreEqual(
                new[]
                {
                    GaitMapping.Idle, GaitMapping.SlowestWalk, GaitMapping.Walk, GaitMapping.Run, GaitMapping.Sprint
                },
                children.Select(x => x.threshold));
            CollectionAssert.AreEqual(
                new Motion[] { args.Idle, args.Walk, args.Walk, args.Run, args.Sprint },
                children.Select(x => x.motion));
        }

        [Test]
        public void Strafing_has_its_idle_at_the_centre_and_a_clip_per_direction_on_each_ring()
        {
            var args = ArgsWithEveryClip();
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = TreeOf(NavigationLayerGenerator.StrafingName).children;

            Assert.AreEqual(1 + 2 * StrafeDirections.All.Length, children.Length);
            Assert.AreSame(args.StrafeIdle, ChildAt(children, Vector2.zero).motion);

            foreach (var direction in StrafeDirections.All)
            {
                var walk = ChildAt(children, StrafeDirections.ToVector(direction) * GaitMapping.Walk);
                var run = ChildAt(children, StrafeDirections.ToVector(direction) * GaitMapping.Run);

                Assert.AreSame(args.StrafeWalk.Get(direction), walk.motion, $"Walk {direction}");
                Assert.AreSame(args.StrafeRun.Get(direction), run.motion, $"Run {direction}");
                Assert.IsFalse(walk.mirror || run.mirror, $"{direction} is mirrored.");
            }
        }

        [Test]
        public void Mirroring_plays_the_right_side_clips_mirrored_on_the_left()
        {
            var args = ArgsWithEveryClip();
            args.MirrorStrafeLeft = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = TreeOf(NavigationLayerGenerator.StrafingName).children;

            foreach (var direction in StrafeDirections.All)
            {
                var child = ChildAt(children, StrafeDirections.ToVector(direction) * GaitMapping.Walk);
                var isLeft = StrafeDirections.IsLeft(direction);
                var expected = args.StrafeWalk.Get(isLeft ? StrafeDirections.MirrorOf(direction) : direction);

                Assert.AreSame(expected, child.motion, direction.ToString());
                Assert.AreEqual(isLeft, child.mirror, $"{direction} mirrored");
            }
        }

        [Test]
        public void Strafing_can_use_locomotion_idle_walk_and_run()
        {
            var args = ArgsWithEveryClip();
            args.StrafeUsesLocomotionClips = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = TreeOf(NavigationLayerGenerator.StrafingName).children;
            var forward = StrafeDirections.ToVector(StrafeDirection.Forward);

            Assert.AreSame(args.Idle, ChildAt(children, Vector2.zero).motion);
            Assert.AreSame(args.Walk, ChildAt(children, forward * GaitMapping.Walk).motion);
            Assert.AreSame(args.Run, ChildAt(children, forward * GaitMapping.Run).motion);
            Assert.AreSame(
                args.StrafeWalk.Get(StrafeDirection.Right),
                ChildAt(children, StrafeDirections.ToVector(StrafeDirection.Right) * GaitMapping.Walk).motion,
                "Setup failed: other directions should keep their own clips.");
        }

        [Test]
        public void The_checker_finds_nothing_wrong_with_strafing_split_by_legs()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var findings = Check();

            CollectionAssert.IsEmpty(findings, Describe(findings));
        }

        [Test]
        public void Legs_turning_round_splits_strafing_into_forward_and_backward_legs_trees_on_Strafe_Legs()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var tree = TreeOf(NavigationLayerGenerator.StrafingName);

            Assert.AreEqual(BlendTreeType.Simple1D, tree.blendType);
            Assert.AreEqual(AnimatorParameters.StrafeLegs.Name, tree.blendParameter);
            Assert.IsFalse(tree.useAutomaticThresholds);
            CollectionAssert.AreEqual(
                new[] { NavigationLayerGenerator.ForwardLegsThreshold, NavigationLayerGenerator.BackwardLegsThreshold },
                tree.children.Select(x => x.threshold));
            Assert.AreEqual(NavigationLayerGenerator.StrafingForwardLegsName, tree.children[0].motion.name);
            Assert.AreEqual(NavigationLayerGenerator.StrafingBackwardLegsName, tree.children[1].motion.name);
        }

        [Test]
        public void The_forward_legs_tree_has_the_forward_and_side_clips_with_the_sides_again_on_the_back_diagonals()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = LegsTree(NavigationLayerGenerator.ForwardLegsThreshold).children;

            AssertDirections(children, args, new[]
            {
                (StrafeDirection.Forward, StrafeDirection.Forward),
                (StrafeDirection.ForwardRight, StrafeDirection.ForwardRight),
                (StrafeDirection.Right, StrafeDirection.Right),
                (StrafeDirection.BackRight, StrafeDirection.Right),
                (StrafeDirection.BackLeft, StrafeDirection.Left),
                (StrafeDirection.Left, StrafeDirection.Left),
                (StrafeDirection.ForwardLeft, StrafeDirection.ForwardLeft)
            });
        }

        [Test]
        public void The_backward_legs_tree_has_the_back_clips_with_the_back_diagonals_again_on_the_sides()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var children = LegsTree(NavigationLayerGenerator.BackwardLegsThreshold).children;

            AssertDirections(children, args, new[]
            {
                (StrafeDirection.Right, StrafeDirection.BackRight),
                (StrafeDirection.BackRight, StrafeDirection.BackRight),
                (StrafeDirection.Back, StrafeDirection.Back),
                (StrafeDirection.BackLeft, StrafeDirection.BackLeft),
                (StrafeDirection.Left, StrafeDirection.BackLeft)
            });
        }

        [Test]
        public void Split_by_legs_the_left_side_still_mirrors_the_right()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            args.MirrorStrafeLeft = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var backwardLegs = LegsTree(NavigationLayerGenerator.BackwardLegsThreshold).children;
            var left = ChildAt(backwardLegs, StrafeDirections.ToVector(StrafeDirection.Left) * GaitMapping.Walk);

            Assert.AreSame(args.StrafeWalk.Get(StrafeDirection.BackRight), left.motion);
            Assert.IsTrue(left.mirror);
        }

        [Test]
        public void The_checker_reports_strafing_split_by_legs_without_its_backward_legs()
        {
            var args = ArgsWithEveryClip();
            args.StrafeLegsTurnRound = true;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);
            var tree = TreeOf(NavigationLayerGenerator.StrafingName);
            tree.children = tree.children.Take(1).ToArray();

            var findings = Check();

            Assert.IsTrue(findings.Any(x => x.Kind == CheckFindingKind.GaitTreeMissing), Describe(findings));
        }

        [Test]
        public void Will_not_build_into_a_layer_that_has_states()
        {
            _controller.layers[0].stateMachine.AddState("Existing");

            Assert.Throws<InvalidOperationException>(
                () => NavigationLayerGenerator.BuildLayer(_controller, 0, new NavigationLayerArgs()));
        }

        [Test]
        public void Clearing_a_layer_removes_everything_in_it()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());
            Assert.IsFalse(NavigationLayerGenerator.IsEmpty(_controller, 0), "Setup failed: the layer is empty.");

            NavigationLayerGenerator.ClearLayer(_controller, 0);

            var root = _controller.layers[0].stateMachine;
            Assert.IsTrue(NavigationLayerGenerator.IsEmpty(_controller, 0));
            CollectionAssert.IsEmpty(root.states);
            CollectionAssert.IsEmpty(root.stateMachines);
            CollectionAssert.IsEmpty(root.anyStateTransitions);
        }

        [Test]
        public void A_cleared_layer_can_be_built_again_and_passes_the_checker()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());
            NavigationLayerGenerator.ClearLayer(_controller, 0);

            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());

            var findings = Check();
            CollectionAssert.IsEmpty(findings, Describe(findings));
        }

        [Test]
        public void Replacing_a_layer_leaves_the_others_and_their_parameters()
        {
            _controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            _controller.layers[0].stateMachine.AddState("Old Idle");
            NavigationLayerGenerator.AddLayer(_controller, "Upper Body");
            var upperBodyState = _controller.layers[1].stateMachine.AddState("Wave");

            NavigationLayerGenerator.ClearLayer(_controller, 0);
            NavigationLayerGenerator.BuildLayer(_controller, 0, ArgsWithEveryClip());

            Assert.AreEqual(2, _controller.layers.Length);
            Assert.AreSame(upperBodyState, _controller.layers[1].stateMachine.states.Single().state);
            Assert.IsTrue(_controller.parameters.Any(x => x.name == "Wave"));
            Assert.IsTrue(NavigationAnimatorLayout.Find(_controller).Locomotion.HasSome());
            Assert.AreEqual(0, NavigationAnimatorLayout.Find(_controller).LayerIndex);
        }

        [Test]
        public void Builds_into_a_new_layer_added_at_the_bottom_at_full_weight()
        {
            _controller.layers[0].stateMachine.AddState("Existing");

            var index = NavigationLayerGenerator.AddLayer(_controller, NavigationLayerGenerator.DefaultLayerName);
            NavigationLayerGenerator.BuildLayer(_controller, index, ArgsWithEveryClip());

            Assert.AreEqual(1, index);
            Assert.AreEqual(NavigationLayerGenerator.DefaultLayerName, _controller.layers[index].name);
            Assert.AreEqual(1f, _controller.layers[index].defaultWeight);
            Assert.AreEqual(index, NavigationAnimatorLayout.Find(_controller).LayerIndex);
        }

        BlendTree LegsTree(float threshold)
        {
            var tree = TreeOf(NavigationLayerGenerator.StrafingName);
            var child = tree.children.Single(x => Mathf.Approximately(x.threshold, threshold));
            return Track((BlendTree)child.motion);
        }

        static void AssertDirections(
            ChildMotion[] children,
            NavigationLayerArgs args,
            (StrafeDirection position, StrafeDirection clipOf)[] expected)
        {
            Assert.AreEqual(1 + 2 * expected.Length, children.Length, "Idle, then each place on both rings.");
            Assert.AreSame(args.StrafeIdle, ChildAt(children, Vector2.zero).motion);

            foreach (var (position, clipOf) in expected)
            {
                var walk = ChildAt(children, StrafeDirections.ToVector(position) * GaitMapping.Walk);
                var run = ChildAt(children, StrafeDirections.ToVector(position) * GaitMapping.Run);

                Assert.AreSame(args.StrafeWalk.Get(clipOf), walk.motion, $"Walk {position}");
                Assert.AreSame(args.StrafeRun.Get(clipOf), run.motion, $"Run {position}");
            }
        }

        NavigationLayerArgs ArgsWithEveryClip()
        {
            var args = new NavigationLayerArgs
            {
                Idle = Clip("Idle"),
                Walk = Clip("Walk"),
                Run = Clip("Run"),
                Sprint = Clip("Sprint"),
                Airborne = Clip("Airborne"),
                Falling = Clip("Falling"),
                StrafeIdle = Clip("Strafe Idle")
            };

            foreach (var direction in StrafeDirections.All)
            {
                args.StrafeWalk.Set(direction, Clip($"Strafe Walk {direction}"));
                args.StrafeRun.Set(direction, Clip($"Strafe Run {direction}"));
            }

            return args;
        }

        IReadOnlyList<CheckFinding> Check()
        {
            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved), "Setup failed.");
            return AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));
        }

        BlendTree TreeOf(string stateName)
        {
            var state = _controller.layers[0].stateMachine.states.Single(x => x.state.name == stateName).state;
            return Track((BlendTree)state.motion);
        }

        static string NameOf<T>(Maybe<T> part) where T : Object => part.HasSome(out var found) ? found.name : null;

        static ChildMotion ChildAt(ChildMotion[] children, Vector2 position) =>
            children.Single(x => (x.position - position).sqrMagnitude < 0.0001f);

        AnimationClip Clip(string name) => Track(new AnimationClip { name = name });

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        static string Describe(IEnumerable<CheckFinding> findings) =>
            "Findings: " + string.Join(" | ", findings.Select(x => x.ToString()));
    }
}
