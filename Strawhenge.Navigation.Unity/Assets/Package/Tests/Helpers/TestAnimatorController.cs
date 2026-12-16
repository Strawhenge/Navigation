using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Helpers
{
    // Animator controllers for tests, built with UnityEditor.Animations, so only in the Editor, where PlayMode
    // tests run. Without a controller, every parameter MovementAnimationSyncScript sets logs "Animator is not
    // playing an AnimatorController".
    static class TestAnimatorController
    {
        public const int PivotId = 1;
        public const int LandingId = 2;

        // The tags on the pivot and landing states, to tell when the Animator is playing one: the setup tools'
        // (GeneratedStateTags; TestAnimatorControllerLayoutTests checks they match).
        public const string PivotTag = "Pivot";
        public const string LandingTag = "Landing";

        // CreateWithUpperBodyLayer's layer and its states.
        public const string UpperBodyLayer = "Upper Body";
        public const int UpperBodyLayerIndex = 1;
        public const string UpperBodyDefaultState = "Default";
        public const string UpperBodyState = "Emote";

        // How long the pivot and landing states play before they exit.
        public const float ClipLength = 0.2f;

        static AnimationClip _clip;

        // The parameters MovementAnimationSyncScript sets and one empty state, and nothing else: no behaviours or
        // blend trees. Tests that play the Animator's part call the behaviours themselves, and none run on their
        // own to interfere.
        public static RuntimeAnimatorController Create()
        {
#if UNITY_EDITOR
            var controller = CreateEmpty();
            controller.layers[0].stateMachine.defaultState = controller.layers[0].stateMachine.AddState("Idle");
            AnimatorParameterContract.Ensure(controller);
            return controller;
#else
            return null;
#endif
        }

        // A consumer's controller, as the setup tools build it: the navigation layer (NavigationLayerGenerator,
        // with no clips), one pivot for PivotId (PivotStateGenerator) and one landing for LandingId
        // (LandingStateGenerator). The pivot is entered from Locomotion while Pivoting is set and on its ID, the
        // landing from Any State while Landing is set and on its ID; each plays for ClipLength and exits, or stops
        // as soon as its flag is cleared. Transitions take no time, so tests don't wait for blends.
        public static RuntimeAnimatorController CreateWithPivotAndLandingStates()
        {
#if UNITY_EDITOR
            var controller = CreateEmpty();
            NavigationLayerGenerator.BuildLayer(controller, 0, new NavigationLayerArgs());

            PivotStateGenerator.AddPivot(controller, new AddPivotArgs
            {
                Name = PivotTag,
                Clip = GetClip(),
                Id = PivotId,
                TransitionDuration = 0f,
                ExitTime = 1f
            });

            LandingStateGenerator.AddLanding(controller, new AddLandingArgs
            {
                Name = LandingTag,
                Clip = GetClip(),
                Id = LandingId,
                TransitionDuration = 0f,
                ExitTime = 1f,
                StopDuration = 0f
            });

            return controller;
#else
            return null;
#endif
        }

        // Create's, with a layer above it like a game's upper body layer: an empty default state, and a state with a
        // clip. There are no transitions; tests play the states themselves.
        public static RuntimeAnimatorController CreateWithUpperBodyLayer()
        {
#if UNITY_EDITOR
            var controller = (AnimatorController)Create();

            // Added whole rather than by name, as that gives it a weight of 0.
            var stateMachine = new AnimatorStateMachine { name = UpperBodyLayer };
            stateMachine.defaultState = stateMachine.AddState(UpperBodyDefaultState);
            stateMachine.AddState(UpperBodyState).motion = GetClip();

            controller.AddLayer(new AnimatorControllerLayer
            {
                name = UpperBodyLayer,
                defaultWeight = 1f,
                stateMachine = stateMachine
            });

            return controller;
#else
            return null;
#endif
        }

        // Another clip like the controllers' (lasting ClipLength, animating nothing), e.g. to put in an
        // AnimatorOverrideController in place of theirs. The caller destroys it.
        public static AnimationClip CreateClip(string name)
        {
            var clip = new AnimationClip { name = name };
            clip.SetCurve("Unbound", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0, ClipLength, 0));
            return clip;
        }

#if UNITY_EDITOR
        static AnimatorController CreateEmpty()
        {
            var controller = new AnimatorController { name = "Test Animator Controller" };
            controller.AddLayer("Base Layer");
            return controller;
        }
#endif

        // A clip that lasts ClipLength and animates nothing: its curve is bound to a child that doesn't exist.
        // Shared by every controller and never destroyed.
        static AnimationClip GetClip()
        {
            if (_clip != null)
                return _clip;

            _clip = CreateClip("Test Clip");
            _clip.hideFlags = HideFlags.HideAndDontSave;

            return _clip;
        }
    }
}
