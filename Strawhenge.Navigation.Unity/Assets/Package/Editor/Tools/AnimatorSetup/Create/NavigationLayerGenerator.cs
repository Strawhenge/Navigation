using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // Builds the package's navigation layer into an empty layer of a controller:
    // - every parameter MovementAnimationSyncScript sets (other parameters are left alone);
    // - Locomotion and Strafing, blending on the gaits (GaitMapping) at their speed parameters, kept in step by
    //   CycleSyncStateMachineBehaviours, switching on 'Strafing';
    // - empty Pivot and Landing sub-state machines with their behaviours, for the add tools to fill, leaving to
    //   Strafing when strafing, else Locomotion;
    // - a Jumping sub-state machine with the airborne and falling states, entered on 'Jumping' / 'Falling', and
    //   leaving straight to Strafing or Locomotion.
    // A consumer's controller usually has other layers, so it builds into a layer it's given: a new one, or an
    // existing one cleared first. Works on an in-memory controller as on a saved one: blend trees are added to a
    // saved controller's asset, and removed from it when their layer is cleared.
    static class NavigationLayerGenerator
    {
        public const string DefaultLayerName = "Navigation";
        public const string LocomotionName = "Locomotion";
        public const string StrafingName = "Strafing";
        public const string PivotName = "Pivot";
        public const string LandingName = "Landing";
        public const string JumpingName = "Jumping";
        public const string AirborneName = "Airborne";
        public const string FallingName = "Falling";

        const float Duration = 0.25f;
        const float QuickDuration = 0.1f;

        // Adds an empty layer at the bottom, at full weight, and returns its index.
        public static int AddLayer(AnimatorController controller, string name)
        {
            controller.AddLayer(controller.MakeUniqueLayerName(name));

            var layers = controller.layers;
            var index = layers.Length - 1;
            layers[index].defaultWeight = 1f;
            controller.layers = layers;

            return index;
        }

        // True if the layer has nothing in it: no states, sub-state machines, Any State or Entry transitions, or
        // behaviours.
        public static bool IsEmpty(AnimatorController controller, int layerIndex)
        {
            var root = controller.layers[layerIndex].stateMachine;

            return root.states.Length == 0 &&
                   root.stateMachines.Length == 0 &&
                   root.anyStateTransitions.Length == 0 &&
                   root.entryTransitions.Length == 0 &&
                   root.behaviours.Length == 0;
        }

        // Removes everything in the layer: its states (and their blend trees), sub-state machines, Any State and
        // Entry transitions, and behaviours. The layer itself (name, weight, mask, blending) stays.
        public static void ClearLayer(AnimatorController controller, int layerIndex)
        {
            var root = controller.layers[layerIndex].stateMachine;
            var trees = AnimatorControllerWalker.States(root)
                .SelectMany(x => BlendTreesIn(x.motion))
                .Distinct()
                .ToArray();
            var behaviours = root.behaviours;

            foreach (var transition in root.anyStateTransitions)
                root.RemoveAnyStateTransition(transition);

            foreach (var transition in root.entryTransitions)
                root.RemoveEntryTransition(transition);

            foreach (var child in root.stateMachines)
                root.RemoveStateMachine(child.stateMachine);

            foreach (var child in root.states)
                root.RemoveState(child.state);

            root.behaviours = Array.Empty<StateMachineBehaviour>();

            foreach (var behaviour in behaviours)
                DestroyOwned(controller, behaviour);

            foreach (var tree in trees)
                DestroyOwned(controller, tree);
        }

        // Builds the navigation layer into the empty layer given (AddLayer, or ClearLayer first).
        public static void BuildLayer(AnimatorController controller, int layerIndex, NavigationLayerArgs args)
        {
            if (!IsEmpty(controller, layerIndex))
            {
                throw new InvalidOperationException(
                    $"Layer '{controller.layers[layerIndex].name}' of '{controller.name}' isn't empty. Clear it " +
                    "first.");
            }

            var root = controller.layers[layerIndex].stateMachine;

            AnimatorParameterContract.Ensure(controller);

            var locomotion = root.AddState(LocomotionName, new Vector3(300f, 0f));
            locomotion.motion = LocomotionTree(controller, args);
            SetStateParameters(
                locomotion, AnimatorParameters.MoveAnimationSpeed, AnimatorParameters.LocomotionCycleOffset);
            AddCycleSync(locomotion, CycleSyncState.Locomotion);
            root.defaultState = locomotion;

            var strafing = root.AddState(StrafingName, new Vector3(300f, 200f));
            strafing.motion = StrafingTree(controller, args);
            SetStateParameters(
                strafing, AnimatorParameters.StrafeAnimationSpeed, AnimatorParameters.StrafeCycleOffset);
            AddCycleSync(strafing, CycleSyncState.Strafing);

            AddTransition(locomotion, strafing, Duration, If(AnimatorParameters.Strafing));
            AddTransition(strafing, locomotion, Duration, IfNot(AnimatorParameters.Strafing));

            var pivot = root.AddStateMachine(PivotName, new Vector3(600f, -100f));
            pivot.AddStateMachineBehaviour<PivotStateMachineBehaviour>();
            AddExitsToStrafingOrLocomotion(root, pivot, strafing, locomotion);

            var landing = root.AddStateMachine(LandingName, new Vector3(600f, 300f));
            landing.AddStateMachineBehaviour<LandingStateMachineBehaviour>();
            AddExitsToStrafingOrLocomotion(root, landing, strafing, locomotion);

            var jumping = root.AddStateMachine(JumpingName, new Vector3(600f, 100f));
            var airborne = jumping.AddState(AirborneName, new Vector3(300f, 0f));
            airborne.motion = args.Airborne;
            jumping.defaultState = airborne;
            var falling = jumping.AddState(FallingName, new Vector3(300f, 150f));
            falling.motion = args.Falling;

            foreach (var groundState in new[] { locomotion, strafing })
            {
                AddTransition(groundState, airborne, Duration, If(AnimatorParameters.Jumping));
                AddTransition(groundState, falling, Duration, If(AnimatorParameters.Falling));
            }

            AddTransition(airborne, falling, Duration, If(AnimatorParameters.Falling));
            AddLeaveToStrafingOrLocomotion(airborne, AnimatorParameters.Jumping, strafing, locomotion);
            AddLeaveToStrafingOrLocomotion(falling, AnimatorParameters.Falling, strafing, locomotion);
        }

        static IEnumerable<BlendTree> BlendTreesIn(Motion motion)
        {
            if (motion is not BlendTree tree)
                yield break;

            yield return tree;

            foreach (var child in tree.children)
            {
                foreach (var nested in BlendTreesIn(child.motion))
                    yield return nested;
            }
        }

        // Destroys what was stored in the controller's own asset (or made in memory with it), but never a blend
        // tree saved as an asset of its own and shared with other controllers.
        static void DestroyOwned(AnimatorController controller, Object owned)
        {
            if (owned == null)
                return;

            if (!EditorUtility.IsPersistent(controller))
            {
                if (!EditorUtility.IsPersistent(owned))
                    Object.DestroyImmediate(owned);

                return;
            }

            if (AssetDatabase.GetAssetPath(owned) == AssetDatabase.GetAssetPath(controller) &&
                !AssetDatabase.IsMainAsset(owned))
                Object.DestroyImmediate(owned, allowDestroyingAssets: true);
        }

        static BlendTree LocomotionTree(AnimatorController controller, NavigationLayerArgs args)
        {
            var tree = CreateTree(controller, LocomotionName);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = AnimatorParameters.LocomotionGait.Name;
            tree.useAutomaticThresholds = false;

            tree.AddChild(args.Idle, GaitMapping.Idle);
            tree.AddChild(args.Walk, GaitMapping.SlowestWalk);
            tree.AddChild(args.Walk, GaitMapping.Walk);
            tree.AddChild(args.Run, GaitMapping.Run);
            tree.AddChild(args.Sprint, GaitMapping.Sprint);

            return tree;
        }

        static BlendTree StrafingTree(AnimatorController controller, NavigationLayerArgs args)
        {
            var tree = CreateTree(controller, StrafingName);
            tree.blendType = BlendTreeType.FreeformDirectional2D;
            tree.blendParameter = AnimatorParameters.StrafeGaitX.Name;
            tree.blendParameterY = AnimatorParameters.StrafeGaitY.Name;

            tree.AddChild(args.StrafeUsesLocomotionClips ? args.Idle : args.StrafeIdle, Vector2.zero);
            AddRing(tree, args, args.StrafeWalk, args.Walk, GaitMapping.Walk);
            AddRing(tree, args, args.StrafeRun, args.Run, GaitMapping.Run);

            return tree;
        }

        // A clip per direction at the ring's radius. Left-side children mirror their right-side clip when asked.
        static void AddRing(
            BlendTree tree,
            NavigationLayerArgs args,
            StrafeRingClips clips,
            AnimationClip locomotionClip,
            float radius)
        {
            foreach (var direction in StrafeDirections.All)
            {
                var mirror = args.MirrorStrafeLeft && StrafeDirections.IsLeft(direction);
                var clip = direction == StrafeDirection.Forward && args.StrafeUsesLocomotionClips
                    ? locomotionClip
                    : clips.Get(mirror ? StrafeDirections.MirrorOf(direction) : direction);

                tree.AddChild(clip, StrafeDirections.ToVector(direction) * radius);

                if (!mirror)
                    continue;

                var children = tree.children;
                children[^1].mirror = true;
                tree.children = children;
            }
        }

        // A blend tree stored in the controller's asset when the controller is saved, as Unity's own
        // CreateBlendTreeInController does, so it isn't lost.
        static BlendTree CreateTree(AnimatorController controller, string name)
        {
            var tree = new BlendTree { name = name };

            if (EditorUtility.IsPersistent(controller))
            {
                tree.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(tree, controller);
            }

            return tree;
        }

        static void SetStateParameters(
            AnimatorState state,
            AnimatorParameter speed,
            AnimatorParameter cycleOffset)
        {
            state.speedParameterActive = true;
            state.speedParameter = speed.Name;
            state.cycleOffsetParameterActive = true;
            state.cycleOffsetParameter = cycleOffset.Name;
        }

        // Its phase shift is left at 0: it depends on the clips (where a foot lands in each).
        static void AddCycleSync(AnimatorState state, CycleSyncState cycleSyncState)
        {
            var behaviour = state.AddStateMachineBehaviour<CycleSyncStateMachineBehaviour>();

            var serializedBehaviour = new SerializedObject(behaviour);
            serializedBehaviour.FindProperty(CycleSyncStateMachineBehaviour.StateFieldName).enumValueIndex =
                (int)cycleSyncState;
            serializedBehaviour.ApplyModifiedPropertiesWithoutUndo();
        }

        // Leaving the sub-state machine (its states going to Exit): to Strafing while strafing, else Locomotion.
        static void AddExitsToStrafingOrLocomotion(
            AnimatorStateMachine root,
            AnimatorStateMachine subStateMachine,
            AnimatorState strafing,
            AnimatorState locomotion)
        {
            root.AddStateMachineTransition(subStateMachine, strafing)
                .AddCondition(AnimatorConditionMode.If, 0, AnimatorParameters.Strafing.Name);
            root.AddStateMachineTransition(subStateMachine, locomotion)
                .AddCondition(AnimatorConditionMode.IfNot, 0, AnimatorParameters.Strafing.Name);
        }

        // Once the flag is cleared: to Strafing while strafing, else Locomotion.
        static void AddLeaveToStrafingOrLocomotion(
            AnimatorState state,
            AnimatorParameter flag,
            AnimatorState strafing,
            AnimatorState locomotion)
        {
            AddTransition(state, strafing, QuickDuration, IfNot(flag), If(AnimatorParameters.Strafing));
            AddTransition(state, locomotion, QuickDuration, IfNot(flag), IfNot(AnimatorParameters.Strafing));
        }

        static void AddTransition(
            AnimatorState from,
            AnimatorState to,
            float duration,
            params (AnimatorConditionMode mode, string parameter)[] conditions)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;

            foreach (var (mode, parameter) in conditions)
                transition.AddCondition(mode, 0, parameter);
        }

        static (AnimatorConditionMode, string) If(AnimatorParameter parameter) =>
            (AnimatorConditionMode.If, parameter.Name);

        static (AnimatorConditionMode, string) IfNot(AnimatorParameter parameter) =>
            (AnimatorConditionMode.IfNot, parameter.Name);
    }
}
