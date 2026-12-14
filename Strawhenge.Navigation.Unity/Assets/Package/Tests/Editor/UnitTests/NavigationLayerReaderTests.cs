using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The navigation layer wizard's update loads its fields from the layer: reading a layer the generator built gives
    // back the clips and options it was built from.
    public class NavigationLayerReaderTests
    {
        readonly List<Object> _created = new();
        AnimatorController _controller;

        [SetUp]
        public void SetUp()
        {
            _controller = Track(TestControllers.Empty());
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
        public void Reads_back_the_clips_and_options_it_was_built_from(
            [Values] bool legsTurnRound,
            [Values] bool mirror,
            [Values] bool usesLocomotionClips)
        {
            var args = TestLayerArgs.WithEveryClip(Clip);
            args.StrafeLegsTurnRound = legsTurnRound;
            args.MirrorStrafeLeft = mirror;
            args.StrafeUsesLocomotionClips = usesLocomotionClips;
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var reading = Read();

            Assert.IsTrue(reading.CanReadLocomotion, Describe(reading));
            Assert.IsTrue(reading.CanReadStrafing, Describe(reading));
            CollectionAssert.IsEmpty(reading.Problems);
            AssertSameClipsPlay(args, reading.Args);
        }

        [Test]
        public void Reads_the_airborne_and_falling_clips()
        {
            var args = TestLayerArgs.WithEveryClip(Clip);
            NavigationLayerGenerator.BuildLayer(_controller, 0, args);

            var read = Read().Args;

            Assert.AreSame(args.Airborne, read.Airborne);
            Assert.AreSame(args.Falling, read.Falling);
        }

        [Test]
        public void A_strafing_child_where_none_goes_makes_the_strafing_tree_unreadable()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, TestLayerArgs.WithEveryClip(Clip));
            StrafingTree().AddChild(Clip("Odd One"), new Vector2(0.3f, 0.3f));

            var reading = Read();

            Assert.IsFalse(reading.CanReadStrafing);
            Assert.IsTrue(reading.CanReadLocomotion, "Setup failed: Locomotion's tree should still be readable.");
            Assert.IsTrue(reading.Problems.Any(x => x.Contains("Odd One")), Describe(reading));
        }

        [Test]
        public void Only_some_left_side_children_mirrored_makes_the_strafing_tree_unreadable()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, TestLayerArgs.WithEveryClip(Clip));
            var tree = StrafingTree();
            var children = tree.children;
            children[children.Length - 1].mirror = true;
            tree.children = children;

            var reading = Read();

            Assert.IsFalse(reading.CanReadStrafing, Describe(reading));
        }

        [Test]
        public void A_locomotion_child_at_another_gait_makes_the_locomotion_tree_unreadable()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, TestLayerArgs.WithEveryClip(Clip));
            LocomotionTree().AddChild(Clip("Jog"), 1.5f);

            var reading = Read();

            Assert.IsFalse(reading.CanReadLocomotion);
            Assert.IsTrue(reading.CanReadStrafing, "Setup failed: Strafing's tree should still be readable.");
        }

        [Test]
        public void Empty_states_can_be_read()
        {
            NavigationLayerGenerator.BuildLayer(_controller, 0, TestLayerArgs.WithEveryClip(Clip));
            State(NavigationLayerGenerator.LocomotionName).motion = null;
            State(NavigationLayerGenerator.StrafingName).motion = null;

            var reading = Read();

            Assert.IsTrue(reading.CanReadLocomotion && reading.CanReadStrafing, Describe(reading));
            Assert.IsNull(reading.Args.Walk);
        }

        NavigationLayerReading Read() => NavigationLayerReader.Read(NavigationAnimatorLayout.Find(_controller));

        // What plays where: left-side clips only count when not mirrored, and Strafing's own idle and forward clips
        // only when Locomotion's aren't used.
        static void AssertSameClipsPlay(NavigationLayerArgs expected, NavigationLayerArgs actual)
        {
            Assert.AreSame(expected.Idle, actual.Idle, "Idle");
            Assert.AreSame(expected.Walk, actual.Walk, "Walk");
            Assert.AreSame(expected.Run, actual.Run, "Run");
            Assert.AreSame(expected.Sprint, actual.Sprint, "Sprint");
            Assert.AreEqual(expected.StrafeLegsTurnRound, actual.StrafeLegsTurnRound, "Legs turn round");
            Assert.AreEqual(expected.MirrorStrafeLeft, actual.MirrorStrafeLeft, "Mirror");
            Assert.AreEqual(expected.StrafeUsesLocomotionClips, actual.StrafeUsesLocomotionClips, "Uses Locomotion's");

            if (!expected.StrafeUsesLocomotionClips)
                Assert.AreSame(expected.StrafeIdle, actual.StrafeIdle, "Strafe idle");

            foreach (var direction in StrafeDirections.All)
            {
                if (expected.MirrorStrafeLeft && StrafeDirections.IsLeft(direction))
                    continue;

                if (expected.StrafeUsesLocomotionClips && direction == StrafeDirection.Forward)
                    continue;

                Assert.AreSame(
                    expected.StrafeWalk.Get(direction), actual.StrafeWalk.Get(direction), $"Walk {direction}");
                Assert.AreSame(
                    expected.StrafeRun.Get(direction), actual.StrafeRun.Get(direction), $"Run {direction}");
            }
        }

        AnimatorState State(string name) =>
            _controller.layers[0].stateMachine.states.Single(x => x.state.name == name).state;

        BlendTree LocomotionTree() => Track((BlendTree)State(NavigationLayerGenerator.LocomotionName).motion);

        BlendTree StrafingTree() => Track((BlendTree)State(NavigationLayerGenerator.StrafingName).motion);

        AnimationClip Clip(string name) => Track(new AnimationClip { name = name });

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        static string Describe(NavigationLayerReading reading) =>
            "Problems: " + string.Join(" | ", reading.Problems);
    }
}
