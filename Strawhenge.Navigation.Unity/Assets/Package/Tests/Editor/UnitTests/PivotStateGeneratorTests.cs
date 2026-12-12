using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // Add pivot puts a pivot in the navigation layer as the Animation contract needs it.
    public class PivotStateGeneratorTests
    {
        readonly List<Object> _created = new();
        AnimatorController _controller;
        AnimationClip _clip;

        [SetUp]
        public void SetUp()
        {
            _controller = Track(new AnimatorController { name = "Test Controller" });
            _controller.AddLayer("Base Layer");
            NavigationLayerGenerator.BuildLayer(_controller, 0, EveryClip());
            _clip = Clip("Running Turn");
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
        public void Adds_a_state_in_the_pivot_sub_state_machine_entered_from_locomotion_on_its_id()
        {
            var state = PivotStateGenerator.AddPivot(_controller, Args(id: 3)).Single();

            var layout = NavigationAnimatorLayout.Find(_controller);
            Assert.IsTrue(
                FoundPart.Of(layout.Pivot).states.Any(x => x.state == state),
                "Not in the pivot sub-state machine.");
            Assert.AreSame(_clip, state.motion);
            Assert.AreEqual(GeneratedStateTags.Pivot, state.tag);
            Assert.IsFalse(state.mirror);

            var enter = FoundPart.Of(layout.Locomotion).transitions.Single(x => x.destinationState == state);
            Assert.IsTrue(AnimatorConditions.Has(enter, AnimatorParameters.Pivoting, AnimatorConditionMode.If));
            Assert.IsTrue(AnimatorConditions.TryGetId(enter, AnimatorParameters.PivotId, out var id));
            Assert.AreEqual(3, id);
            Assert.IsFalse(enter.hasExitTime);
        }

        [Test]
        public void Leaves_as_its_clip_ends_and_straight_away_when_pivoting_is_cleared()
        {
            var state = PivotStateGenerator.AddPivot(_controller, Args(id: 3)).Single();

            var exits = state.transitions.Where(x => x.isExit).ToArray();
            Assert.IsTrue(
                exits.Any(x => x.hasExitTime && Mathf.Approximately(x.exitTime, AddPivotArgs.DefaultExitTime)),
                "No exit as the clip ends.");
            Assert.IsTrue(
                exits.Any(x => !x.hasExitTime &&
                               AnimatorConditions.Has(x, AnimatorParameters.Pivoting, AnimatorConditionMode.IfNot)),
                "No exit when 'Pivoting' is cleared.");
        }

        [Test]
        public void A_pair_adds_a_state_per_planted_foot_with_the_left_mirrored()
        {
            var args = Args(id: 3);
            args.Name = "Running Turn";
            args.LeftFootPlantedId = 4;

            var states = PivotStateGenerator.AddPivot(_controller, args);

            Assert.AreEqual(2, states.Count);
            Assert.AreEqual(FootVariantNames.RightPlanted("Running Turn"), states[0].name);
            Assert.AreEqual(FootVariantNames.LeftPlanted("Running Turn"), states[1].name);
            Assert.IsFalse(states[0].mirror);
            Assert.IsTrue(states[1].mirror);
            Assert.AreEqual(3, EnteredOn(states[0]));
            Assert.AreEqual(4, EnteredOn(states[1]));
        }

        [Test]
        public void A_clip_starting_on_the_left_foot_mirrors_the_right_foot_version()
        {
            var args = Args(id: 3);
            args.LeftFootPlantedId = 4;
            args.ClipStartsOnLeftFoot = true;

            var states = PivotStateGenerator.AddPivot(_controller, args);

            Assert.IsTrue(states[0].mirror);
            Assert.IsFalse(states[1].mirror);
        }

        [Test]
        public void A_cycle_offset_is_set_on_each_state_with_the_mirrored_half_a_cycle_on()
        {
            var args = Args(id: 3);
            args.LeftFootPlantedId = 4;
            args.CycleOffset = 0.75f;

            var states = PivotStateGenerator.AddPivot(_controller, args);

            Assert.AreEqual(0.75f, CycleOffsetOf(states[0]), 0.0001f);
            Assert.AreEqual(0.25f, CycleOffsetOf(states[1]), 0.0001f);
        }

        [Test]
        public void Without_a_cycle_offset_no_behaviour_is_added()
        {
            var state = PivotStateGenerator.AddPivot(_controller, Args(id: 3)).Single();

            CollectionAssert.IsEmpty(state.behaviours);
        }

        [Test]
        public void Uses_the_speed_and_transition_duration_given()
        {
            var args = Args(id: 3);
            args.Speed = 1.5f;
            args.TransitionDuration = 0.2f;

            var state = PivotStateGenerator.AddPivot(_controller, args).Single();

            Assert.AreEqual(1.5f, state.speed);
            Assert.IsTrue(state.transitions.All(x => Mathf.Approximately(x.duration, 0.2f)));
            var enter = FoundPart.Of(NavigationAnimatorLayout.Find(_controller).Locomotion).transitions
                .Single(x => x.destinationState == state);
            Assert.AreEqual(0.2f, enter.duration, 0.0001f);
        }

        [Test]
        public void The_checker_finds_nothing_wrong_after_adding_pivots()
        {
            PivotStateGenerator.AddPivot(_controller, Args(id: 3));
            var pair = Args(id: 4);
            pair.Name = "Walking Turn";
            pair.LeftFootPlantedId = 5;
            pair.CycleOffset = 0.1f;
            PivotStateGenerator.AddPivot(_controller, pair);

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved), "Setup failed.");
            var findings = AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));

            CollectionAssert.IsEmpty(findings, string.Join(" | ", findings.Select(x => x.ToString())));
        }

        [Test]
        public void Refuses_an_id_locomotion_already_enters_a_pivot_on()
        {
            PivotStateGenerator.AddPivot(_controller, Args(id: 3));

            Assert.IsTrue(PivotStateGenerator.TryFindProblem(_controller, new[] { 3 }, out _));
            Assert.Throws<InvalidOperationException>(() => PivotStateGenerator.AddPivot(_controller, Args(id: 3)));
        }

        [Test]
        public void Refuses_a_pair_with_one_id_for_both_feet()
        {
            var args = Args(id: 3);
            args.LeftFootPlantedId = 3;

            Assert.Throws<InvalidOperationException>(() => PivotStateGenerator.AddPivot(_controller, args));
        }

        [Test]
        public void Refuses_a_controller_without_a_navigation_layer()
        {
            var empty = Track(new AnimatorController { name = "Empty" });
            empty.AddLayer("Base Layer");

            Assert.IsTrue(PivotStateGenerator.TryFindProblem(empty, new[] { 3 }, out _));
            Assert.Throws<InvalidOperationException>(() => PivotStateGenerator.AddPivot(empty, Args(id: 3)));
        }

        [Test]
        public void Finds_no_problem_with_a_free_id()
        {
            Assert.IsFalse(PivotStateGenerator.TryFindProblem(_controller, new[] { 3, 4 }, out _));
        }

        AddPivotArgs Args(int id) => new() { Name = "Turn", Clip = _clip, Id = id };

        int EnteredOn(AnimatorState state)
        {
            var enter = FoundPart.Of(NavigationAnimatorLayout.Find(_controller).Locomotion).transitions
                .Single(x => x.destinationState == state);
            Assert.IsTrue(AnimatorConditions.TryGetId(enter, AnimatorParameters.PivotId, out var id));
            return id;
        }

        static float CycleOffsetOf(AnimatorState state)
        {
            var behaviour = state.behaviours.OfType<LocomotionCycleOffsetStateMachineBehaviour>().Single();
            var serializedBehaviour = new UnityEditor.SerializedObject(behaviour);
            return serializedBehaviour
                .FindProperty(LocomotionCycleOffsetStateMachineBehaviour.CycleOffsetFieldName)
                .floatValue;
        }

        NavigationLayerArgs EveryClip()
        {
            var args = new NavigationLayerArgs
            {
                Idle = Clip("Idle"),
                Walk = Clip("Walk"),
                Run = Clip("Run"),
                Sprint = Clip("Sprint"),
                Airborne = Clip("Airborne"),
                Falling = Clip("Falling"),
                StrafeUsesLocomotionClips = true,
                MirrorStrafeLeft = true
            };

            foreach (var direction in StrafeDirections.All)
            {
                args.StrafeWalk.Set(direction, Clip($"Strafe Walk {direction}"));
                args.StrafeRun.Set(direction, Clip($"Strafe Run {direction}"));
            }

            return args;
        }

        AnimationClip Clip(string name) => Track(new AnimationClip { name = name });

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
