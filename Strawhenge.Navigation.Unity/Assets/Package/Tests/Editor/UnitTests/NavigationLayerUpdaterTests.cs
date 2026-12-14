using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The navigation layer wizard's update builds the gait trees again in place, keeping what's been set up around
    // them, so an existing controller can take a new option (legs turning round) or clip.
    public class NavigationLayerUpdaterTests
    {
        readonly List<Object> _created = new();
        AnimatorController _controller;
        NavigationLayerArgs _args;

        [SetUp]
        public void SetUp()
        {
            _controller = Track(TestControllers.Empty());
            _args = TestLayerArgs.WithEveryClip(Clip);
            NavigationLayerGenerator.BuildLayer(_controller, 0, _args);
        }

        [TearDown]
        public void TearDown()
        {
            Undo.ClearAll();

            foreach (var created in _created)
            {
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void Updating_with_what_was_read_changes_no_clips()
        {
            var read = Read().Args;

            Update(read);

            var readAgain = Read();
            Assert.IsTrue(readAgain.CanReadLocomotion && readAgain.CanReadStrafing, "Setup failed.");
            Assert.AreSame(_args.Walk, readAgain.Args.Walk);
            Assert.AreSame(
                _args.StrafeWalk.Get(StrafeDirection.BackRight),
                readAgain.Args.StrafeWalk.Get(StrafeDirection.BackRight));
        }

        [Test]
        public void Legs_turning_round_splits_an_existing_strafing_tree()
        {
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;

            Update(args);

            var tree = (BlendTree)State(NavigationLayerGenerator.StrafingName).motion;
            Assert.AreEqual(AnimatorParameters.StrafeLegs.Name, tree.blendParameter);
            Assert.AreEqual(2, tree.children.Length);
            Assert.IsTrue(Read().Args.StrafeLegsTurnRound);
        }

        [Test]
        public void Leaves_pivots_behaviours_and_transitions_alone()
        {
            var pivot = SubStateMachine(NavigationLayerGenerator.PivotName);
            var pivotState = pivot.AddState("Running Turn");
            var locomotion = State(NavigationLayerGenerator.LocomotionName);
            var toPivot = locomotion.AddTransition(pivotState);
            var toStrafing = locomotion.transitions.Single(x => GoesTo(x, NavigationLayerGenerator.StrafingName));
            toStrafing.duration = 0.42f;
            var behaviours = locomotion.behaviours;
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;

            Update(args);

            Assert.AreSame(pivotState, pivot.states.Single().state);
            CollectionAssert.Contains(locomotion.transitions, toPivot);
            Assert.AreEqual(0.42f, toStrafing.duration);
            Assert.AreEqual(1, locomotion.transitions.Count(x => GoesTo(x, NavigationLayerGenerator.StrafingName)));
            CollectionAssert.AreEqual(behaviours, locomotion.behaviours);
        }

        [Test]
        public void Keeps_a_childs_cycle_offset_and_time_scale_where_its_clip_stays()
        {
            SetStrafingChild(StrafeDirection.BackRight, cycleOffset: 0.5f, timeScale: 0.9f);
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;

            Update(args);

            var backwardLegs = LegsTree(NavigationLayerGenerator.BackwardLegsThreshold);
            var backRight = ChildAt(backwardLegs, StrafeDirection.BackRight);
            Assert.AreEqual(0.5f, backRight.cycleOffset);
            Assert.AreEqual(0.9f, backRight.timeScale);
        }

        [Test]
        public void A_clip_repeated_on_another_direction_takes_its_cycle_offset()
        {
            SetStrafingChild(StrafeDirection.BackRight, cycleOffset: 0.5f, timeScale: 1f);
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;

            Update(args);

            var backwardLegs = LegsTree(NavigationLayerGenerator.BackwardLegsThreshold);
            var right = ChildAt(backwardLegs, StrafeDirection.Right);
            Assert.AreSame(_args.StrafeWalk.Get(StrafeDirection.BackRight), right.motion, "Setup failed.");
            Assert.AreEqual(0.5f, right.cycleOffset);
        }

        [Test]
        public void A_new_clip_starts_from_no_cycle_offset_and_is_noted()
        {
            SetStrafingChild(StrafeDirection.Back, cycleOffset: 0.5f, timeScale: 1f);
            var args = Read().Args;
            var newBack = Clip("New Back");
            args.StrafeWalk.Set(StrafeDirection.Back, newBack);

            var notes = Update(args);

            var back = ChildAt(StrafingTree(), StrafeDirection.Back);
            Assert.AreSame(newBack, back.motion, "Setup failed.");
            Assert.AreEqual(0f, back.cycleOffset);
            Assert.IsTrue(notes.Any(x => x.Contains("New Back")), string.Join(" | ", notes));
        }

        [Test]
        public void A_tree_it_isnt_asked_to_rebuild_is_left_as_it_is()
        {
            var tree = StrafingTree();
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;

            NavigationLayerUpdater.Update(_controller, args, rebuildLocomotion: true, rebuildStrafing: false);

            Assert.AreSame(tree, State(NavigationLayerGenerator.StrafingName).motion);
        }

        [Test]
        public void Adds_missing_parameters()
        {
            RemoveParameter(AnimatorParameters.StrafeLegs.Name);

            Update(Read().Args);

            Assert.IsTrue(_controller.parameters.Any(x => x.name == AnimatorParameters.StrafeLegs.Name));
        }

        [Test]
        public void Adds_a_missing_strafing_state_with_its_transitions()
        {
            var root = _controller.layers[0].stateMachine;
            root.RemoveState(State(NavigationLayerGenerator.StrafingName));
            Assume.That(NavigationAnimatorLayout.Find(_controller).Strafing.HasSome(), Is.False, "Setup failed.");

            var notes = Update(Read().Args);

            var layout = NavigationAnimatorLayout.Find(_controller);
            Assert.IsTrue(layout.Strafing.HasSome(out var strafing));
            Assert.IsInstanceOf<BlendTree>(strafing.motion);
            var locomotion = State(NavigationLayerGenerator.LocomotionName);
            Assert.IsTrue(locomotion.transitions.Any(x => x.destinationState == strafing), "From Locomotion");
            Assert.IsTrue(strafing.transitions.Any(x => x.destinationState == locomotion), "Back to Locomotion");
            Assert.IsNotEmpty(notes);
        }

        [Test]
        public void Sets_the_falling_clip_chosen()
        {
            var args = Read().Args;
            var newFalling = Clip("New Falling");
            args.Falling = newFalling;

            Update(args);

            var falling = SubStateMachine(NavigationLayerGenerator.JumpingName).states
                .Single(x => x.state.name == NavigationLayerGenerator.FallingName).state;
            Assert.AreSame(newFalling, falling.motion);
        }

        [Test]
        public void Undo_puts_the_layer_back_as_it_was()
        {
            RemoveParameter(AnimatorParameters.StrafeLegs.Name);
            var args = Read().Args;
            args.StrafeLegsTurnRound = true;
            Update(args);
            Assume.That(
                ((BlendTree)State(NavigationLayerGenerator.StrafingName).motion).blendType,
                Is.EqualTo(BlendTreeType.Simple1D),
                "Setup failed: Strafing should have been split.");

            Undo.PerformUndo();

            var restored = State(NavigationLayerGenerator.StrafingName).motion as BlendTree;
            Assert.IsTrue(restored != null, "Strafing's tree");
            Assert.AreEqual(BlendTreeType.FreeformDirectional2D, restored.blendType, "Strafing's tree, not split");
            Assert.IsFalse(
                _controller.parameters.Any(x => x.name == AnimatorParameters.StrafeLegs.Name),
                "The parameter added");
        }

        [Test]
        public void A_controller_without_a_navigation_layer_isnt_updated()
        {
            var other = Track(TestControllers.Empty());

            Assert.Throws<InvalidOperationException>(() => NavigationLayerUpdater.Update(other, _args, true, true));
        }

        NavigationLayerReading Read() => NavigationLayerReader.Read(NavigationAnimatorLayout.Find(_controller));

        IReadOnlyList<string> Update(NavigationLayerArgs args)
        {
            var notes = NavigationLayerUpdater.Update(
                _controller, args, rebuildLocomotion: true, rebuildStrafing: true);

            foreach (var tree in AllTrees())
                Track(tree);

            return notes;
        }

        IEnumerable<BlendTree> AllTrees() =>
            _controller.layers[0].stateMachine.states
                .SelectMany(x => NavigationLayerGenerator.BlendTreesIn(x.state.motion));

        // On the walk ring of the single Strafing tree.
        void SetStrafingChild(StrafeDirection direction, float cycleOffset, float timeScale)
        {
            var tree = StrafingTree();
            var children = tree.children;
            var index = Array.FindIndex(children, x => IsAt(x, direction));
            children[index].cycleOffset = cycleOffset;
            children[index].timeScale = timeScale;
            tree.children = children;
        }

        void RemoveParameter(string name)
        {
            var index = Array.FindIndex(_controller.parameters, x => x.name == name);
            _controller.RemoveParameter(index);
        }

        static bool GoesTo(AnimatorStateTransition transition, string stateName) =>
            transition.destinationState != null && transition.destinationState.name == stateName;

        static ChildMotion ChildAt(BlendTree tree, StrafeDirection direction) =>
            tree.children.Single(x => IsAt(x, direction));

        static bool IsAt(ChildMotion child, StrafeDirection direction) =>
            (child.position - StrafeDirections.ToVector(direction) * GaitMapping.Walk).sqrMagnitude < 0.0001f;

        BlendTree LegsTree(float threshold) =>
            (BlendTree)StrafingTree().children.Single(x => Mathf.Approximately(x.threshold, threshold)).motion;

        BlendTree StrafingTree() => Track((BlendTree)State(NavigationLayerGenerator.StrafingName).motion);

        AnimatorState State(string name) =>
            _controller.layers[0].stateMachine.states.Single(x => x.state.name == name).state;

        AnimatorStateMachine SubStateMachine(string name) =>
            _controller.layers[0].stateMachine.stateMachines.Single(x => x.stateMachine.name == name).stateMachine;

        AnimationClip Clip(string name) => Track(new AnimationClip { name = name });

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
