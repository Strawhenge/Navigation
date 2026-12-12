using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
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
    // Add jump puts a jump wind-up in the navigation layer, entered on the 'Jump' trigger and its ID from both
    // Locomotion and Strafing (the settings decide which jumps play while strafing), going on to the airborne state.
    public class JumpStateGeneratorTests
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

            _clip = Clip("Begin Jump");
            AnimationUtility.SetAnimationEvents(_clip, new[]
            {
                new AnimationEvent { functionName = JumpLaunchEvents.FunctionName }
            });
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
        public void Adds_a_state_in_the_jumping_sub_state_machine_going_on_to_the_airborne_state()
        {
            var state = JumpStateGenerator.AddJump(_controller, Args(id: 4)).Single();

            Assert.IsTrue(
                FoundPart.Of(_layout.Jumping).states.Any(x => x.state == state),
                "Not in the Jumping sub-state machine.");
            Assert.AreSame(_clip, state.motion);
            Assert.AreEqual(GeneratedStateTags.Jump, state.tag);

            var launched = state.transitions.Single();
            Assert.AreSame(FoundPart.Of(_layout.Airborne), launched.destinationState);
            Assert.IsTrue(launched.hasExitTime);
            Assert.AreEqual(AddJumpArgs.DefaultExitTime, launched.exitTime, 0.0001f);
        }

        [Test]
        public void A_jump_is_entered_from_locomotion_and_strafing_on_the_jump_trigger_and_its_id()
        {
            var state = JumpStateGenerator.AddJump(_controller, Args(id: 4)).Single();

            Assert.AreEqual(4, EnteredOn(FoundPart.Of(_layout.Locomotion), state));
            Assert.AreEqual(4, EnteredOn(FoundPart.Of(_layout.Strafing), state));
        }

        [Test]
        public void A_pair_adds_a_state_per_planted_foot_with_the_left_mirrored()
        {
            var args = Args(id: 2);
            args.Name = "Running Jump";
            args.LeftFootPlantedId = 3;

            var states = JumpStateGenerator.AddJump(_controller, args);

            Assert.AreEqual(FootVariantNames.RightPlanted("Running Jump"), states[0].name);
            Assert.AreEqual(FootVariantNames.LeftPlanted("Running Jump"), states[1].name);
            Assert.IsFalse(states[0].mirror);
            Assert.IsTrue(states[1].mirror);
            Assert.AreEqual(2, EnteredOn(FoundPart.Of(_layout.Locomotion), states[0]));
            Assert.AreEqual(3, EnteredOn(FoundPart.Of(_layout.Locomotion), states[1]));
            Assert.AreEqual(2, EnteredOn(FoundPart.Of(_layout.Strafing), states[0]));
            Assert.AreEqual(3, EnteredOn(FoundPart.Of(_layout.Strafing), states[1]));
        }

        [Test]
        public void The_checker_finds_nothing_wrong_after_adding_jumps()
        {
            var standing = Args(id: 1);
            standing.Name = "Standing Jump";
            JumpStateGenerator.AddJump(_controller, standing);

            var running = Args(id: 2);
            running.Name = "Running Jump";
            running.LeftFootPlantedId = 3;
            JumpStateGenerator.AddJump(_controller, running);

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved), "Setup failed.");
            var findings = AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));

            CollectionAssert.IsEmpty(findings, string.Join(" | ", findings.Select(x => x.ToString())));
        }

        [Test]
        public void The_checker_reports_a_wind_up_clip_without_a_launch_event()
        {
            var args = Args(id: 4);
            args.Clip = Clip("No Launch");
            JumpStateGenerator.AddJump(_controller, args);

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved), "Setup failed.");
            var findings = AnimatorControllerChecker.Check(new AnimatorCheckArgs(resolved));

            Assert.IsTrue(findings.Any(x => x.Kind == CheckFindingKind.MissingJumpLaunchEvent));
        }

        [Test]
        public void Refuses_an_id_already_entered()
        {
            JumpStateGenerator.AddJump(_controller, Args(id: 4));

            Assert.IsTrue(JumpStateGenerator.TryFindProblem(_controller, new[] { 4 }, out _));
            Assert.Throws<InvalidOperationException>(() => JumpStateGenerator.AddJump(_controller, Args(id: 4)));
        }

        [Test]
        public void Refuses_an_id_strafing_already_enters()
        {
            var transition = FoundPart.Of(_layout.Strafing).AddTransition(FoundPart.Of(_layout.Airborne));
            transition.AddCondition(AnimatorConditionMode.Equals, 4, AnimatorParameters.JumpId.Name);

            Assert.IsTrue(JumpStateGenerator.TryFindProblem(_controller, new[] { 4 }, out _));
        }

        [Test]
        public void Finds_no_problem_with_a_free_id()
        {
            Assert.IsFalse(JumpStateGenerator.TryFindProblem(_controller, new[] { 4, 5 }, out _));
        }

        [Test]
        public void Refuses_a_controller_without_a_navigation_layer()
        {
            var empty = Track(new AnimatorController { name = "Empty" });
            empty.AddLayer("Base Layer");

            Assert.IsTrue(JumpStateGenerator.TryFindProblem(empty, new[] { 4 }, out _));
        }

        [Test]
        public void Adds_a_launch_event_at_the_point_given()
        {
            var clip = Clip("Jump Without Event");
            clip.SetCurve("Unbound", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, 2f, 0f));
            Assert.IsFalse(JumpLaunchEvents.Has(clip), "Setup failed: the clip has the event.");

            Assert.IsFalse(JumpLaunchEvents.HasProblemAdding(clip, 0.25f, out _));
            Assert.IsTrue(JumpLaunchEvents.Has(clip));
            var launch = AnimationUtility.GetAnimationEvents(clip).Single();
            Assert.AreEqual(0.5f, launch.time, 0.0001f);
        }

        AddJumpArgs Args(int id) => new() { Name = "Begin Jump", Clip = _clip, Id = id };

        static int EnteredOn(AnimatorState source, AnimatorState windUp)
        {
            var enter = source.transitions.Single(x => x.destinationState == windUp);
            Assert.IsTrue(AnimatorConditions.Has(enter, AnimatorParameters.Jump, AnimatorConditionMode.If));
            Assert.IsTrue(AnimatorConditions.TryGetId(enter, AnimatorParameters.JumpId, out var id));
            return id;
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
