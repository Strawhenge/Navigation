using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // Add landing puts a landing in the navigation layer as the Animation contract needs it.
    public class LandingStateGeneratorTests
    {
        readonly List<Object> _created = new();
        AnimatorController _controller;
        NavigationAnimatorLayout _layout;
        AnimationClip _clip;

        [SetUp]
        public void SetUp()
        {
            _controller = Track(new AnimatorController { name = "Test Controller" });
            _controller.AddLayer("Base Layer");
            NavigationLayerGenerator.BuildLayer(_controller, 0, EveryClip());
            _layout = NavigationAnimatorLayout.Find(_controller);
            _clip = Clip("Hard Landing");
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
        public void Adds_a_state_in_the_landing_sub_state_machine()
        {
            var state = LandingStateGenerator.AddLanding(_controller, Args(id: 2));

            Assert.IsTrue(
                FoundPart.Of(_layout.Landing).states.Any(x => x.state == state),
                "Not in the landing sub-state machine.");
            Assert.AreSame(_clip, state.motion);
            Assert.AreEqual(GeneratedStateTags.Landing, state.tag);
        }

        [Test]
        public void Is_entered_from_any_state_on_landing_and_its_id_without_transitioning_to_itself()
        {
            var state = LandingStateGenerator.AddLanding(_controller, Args(id: 2));

            var enter = _controller.layers[0].stateMachine.anyStateTransitions.Single(x => x.destinationState == state);
            Assert.IsFalse(enter.canTransitionToSelf);
            Assert.IsFalse(enter.hasExitTime);
            Assert.IsTrue(AnimatorConditions.Has(enter, AnimatorParameters.Landing, AnimatorConditionMode.If));
            Assert.IsTrue(AnimatorConditions.TryGetId(enter, AnimatorParameters.LandingId, out var id));
            Assert.AreEqual(2, id);
        }

        [Test]
        public void Leaves_as_its_clip_ends_and_straight_away_when_landing_is_cleared()
        {
            var state = LandingStateGenerator.AddLanding(_controller, Args(id: 2));

            var exits = state.transitions.Where(x => x.isExit).ToArray();
            Assert.IsTrue(
                exits.Any(x => x.hasExitTime && Mathf.Approximately(x.exitTime, AddLandingArgs.DefaultExitTime)),
                "No exit as the clip ends.");
            Assert.IsTrue(
                exits.Any(x => !x.hasExitTime &&
                               AnimatorConditions.Has(x, AnimatorParameters.Landing, AnimatorConditionMode.IfNot)),
                "No exit when 'Landing' is cleared.");
        }

        [Test]
        public void Uses_the_speed_and_transition_duration_given()
        {
            var args = Args(id: 2);
            args.Speed = 1.2f;
            args.TransitionDuration = 0.3f;

            var state = LandingStateGenerator.AddLanding(_controller, args);

            Assert.AreEqual(1.2f, state.speed);
            var enter = _controller.layers[0].stateMachine.anyStateTransitions.Single(x => x.destinationState == state);
            Assert.AreEqual(0.3f, enter.duration, 0.0001f);
        }

        [Test]
        public void The_checker_finds_nothing_wrong_after_adding_landings()
        {
            LandingStateGenerator.AddLanding(_controller, Args(id: 1));
            var hard = Args(id: 2);
            hard.Name = "Hard Landing";
            LandingStateGenerator.AddLanding(_controller, hard);

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved), "Setup failed.");
            var findings = AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));

            CollectionAssert.IsEmpty(findings, string.Join(" | ", findings.Select(x => x.ToString())));
        }

        [Test]
        public void Refuses_an_id_already_used()
        {
            LandingStateGenerator.AddLanding(_controller, Args(id: 2));

            Assert.IsTrue(LandingStateGenerator.TryFindProblem(_controller, 2, out _));
            Assert.Throws<InvalidOperationException>(() => LandingStateGenerator.AddLanding(_controller, Args(id: 2)));
        }

        [Test]
        public void Refuses_a_controller_without_a_navigation_layer()
        {
            var empty = Track(new AnimatorController { name = "Empty" });
            empty.AddLayer("Base Layer");

            Assert.IsTrue(LandingStateGenerator.TryFindProblem(empty, 2, out _));
        }

        [Test]
        public void Finds_no_problem_with_a_free_id()
        {
            Assert.IsFalse(LandingStateGenerator.TryFindProblem(_controller, 2, out _));
        }

        AddLandingArgs Args(int id) => new() { Name = "Landing", Clip = _clip, Id = id };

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
