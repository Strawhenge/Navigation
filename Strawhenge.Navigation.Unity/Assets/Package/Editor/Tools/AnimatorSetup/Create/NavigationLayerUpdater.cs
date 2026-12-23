using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Common.Unity.Editor.Helpers;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // Updates a controller's navigation layer in place, from NavigationLayerArgs (usually NavigationLayerReader's,
    // changed): the Locomotion and Strafing blend trees are built again, keeping each child's cycle offset and time
    // scale where its place and clip are the same (GaitChildCarryOver); missing parameters are added; the airborne
    // and falling states are given the clips chosen; and a missing Strafing state, its state parameters, and the
    // transitions between Locomotion and Strafing are added. Everything else is left as it is: the pivot, landing
    // and jump states and their transitions, the behaviours, transitions already there, and the other layers. One
    // undo step.
    static class NavigationLayerUpdater
    {
        const string UndoName = "Update Navigation Layer";
        const float StrafingOffset = 200f;

        // rebuildLocomotion / rebuildStrafing: false leaves that tree as it is (one NavigationLayerReader couldn't
        // read). Returns notes for the user: what was added, and extras that couldn't be kept.
        public static IReadOnlyList<string> Update(
            AnimatorController controller,
            NavigationLayerArgs args,
            bool rebuildLocomotion,
            bool rebuildStrafing)
        {
            var layout = NavigationAnimatorLayout.Find(controller);

            if (!layout.Locomotion.HasSome(out var locomotion))
            {
                throw new InvalidOperationException(
                    $"'{controller.name}' has no navigation layer to update: no Locomotion state was found.");
            }

            var notes = new List<string>();

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);

            Undo.RecordObject(controller, UndoName);
            AnimatorParameterContract.Ensure(controller);

            if (rebuildLocomotion)
                RebuildTree(controller, locomotion, args, NavigationLayerGenerator.LocomotionTree, notes);

            EnsureStateParameters(
                locomotion, AnimatorParameters.MoveAnimationSpeed, AnimatorParameters.LocomotionCycleOffset);

            AnimatorState strafing;

            if (layout.Strafing.HasSome(out var existingStrafing))
            {
                strafing = existingStrafing;

                if (rebuildStrafing)
                    RebuildTree(controller, strafing, args, NavigationLayerGenerator.StrafingTree, notes);
            }
            else
            {
                strafing = AddStrafing(controller, layout.LayerIndex, locomotion, args);
                notes.Add(
                    $"Added the '{strafing.name}' state. Its cycle sync behaviour's phase shift is 0: set it for " +
                    "your clips. The pivot, landing and jump states don't go to it yet: the checker lists the exits " +
                    "that ignore strafing.");
            }

            EnsureStateParameters(
                strafing, AnimatorParameters.StrafeAnimationSpeed, AnimatorParameters.StrafeCycleOffset);
            EnsureTransition(locomotion, strafing, AnimatorConditionMode.If);
            EnsureTransition(strafing, locomotion, AnimatorConditionMode.IfNot);

            if (layout.Airborne.HasSome(out var airborne))
                SetClip(airborne, args.Airborne);

            if (NavigationLayerReader.FindFalling(locomotion).HasSome(out var falling))
                SetClip(falling, args.Falling);

            EditorUtility.SetDirty(controller);
            Undo.CollapseUndoOperations(group);

            return notes;
        }

        static void RebuildTree(
            AnimatorController controller,
            AnimatorState state,
            NavigationLayerArgs args,
            Func<AnimatorController, NavigationLayerArgs, GaitChildCarryOver, BlendTree> build,
            List<string> notes)
        {
            var carryOver = GaitChildCarryOver.From(state.motion);
            var tree = build(controller, args, carryOver);
            notes.AddRange(carryOver.Notes);

            foreach (var created in NavigationLayerGenerator.BlendTreesIn(tree))
                Undo.RegisterCreatedObjectUndo(created, UndoName);

            var oldTrees = NavigationLayerGenerator.BlendTreesIn(state.motion).ToArray();

            Undo.RecordObject(state, UndoName);
            state.motion = tree;

            foreach (var oldTree in oldTrees)
                DestroyOwned(controller, oldTree);
        }

        // Beside Locomotion, in the same state machine.
        static AnimatorState AddStrafing(
            AnimatorController controller,
            int layerIndex,
            AnimatorState locomotion,
            NavigationLayerArgs args)
        {
            var root = controller.layers[layerIndex].stateMachine;
            var parent = AnimatorControllerWalker.StateMachines(root)
                .First(x => x.states.Any(child => child.state == locomotion));
            var position = parent.states.First(x => x.state == locomotion).position + Vector3.up * StrafingOffset;

            Undo.RecordObject(parent, UndoName);
            var strafing = parent.AddState(NavigationLayerGenerator.StrafingName, position);

            var tree = NavigationLayerGenerator.StrafingTree(controller, args, GaitChildCarryOver.None);
            foreach (var created in NavigationLayerGenerator.BlendTreesIn(tree))
                Undo.RegisterCreatedObjectUndo(created, UndoName);

            strafing.motion = tree;
            NavigationLayerGenerator.AddCycleSync(strafing, CycleSyncState.Strafing);

            return strafing;
        }

        // Only what's off: a parameter something else was chosen for is left for the checker to report.
        static void EnsureStateParameters(AnimatorState state, AnimatorParameter speed, AnimatorParameter cycleOffset)
        {
            if (state.speedParameterActive && state.cycleOffsetParameterActive)
                return;

            Undo.RecordObject(state, UndoName);

            if (!state.speedParameterActive)
            {
                state.speedParameterActive = true;
                state.speedParameter = speed.Name;
            }

            if (!state.cycleOffsetParameterActive)
            {
                state.cycleOffsetParameterActive = true;
                state.cycleOffsetParameter = cycleOffset.Name;
            }
        }

        // A transition on 'Strafing' (If or IfNot), unless there's one already.
        static void EnsureTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
        {
            var exists = from.transitions.Any(x =>
                x.destinationState == to &&
                x.conditions.Any(condition =>
                    condition.parameter == AnimatorParameters.Strafing.Name && condition.mode == mode));

            if (exists)
                return;

            Undo.RecordObject(from, UndoName);
            NavigationLayerGenerator.AddTransition(
                from,
                to,
                NavigationLayerGenerator.StrafeSwitchDuration,
                (mode, AnimatorParameters.Strafing.Name));
        }

        // Only a clip chosen: none leaves the state's motion as it is (the reader gives none for a motion that isn't
        // a clip).
        static void SetClip(AnimatorState state, AnimationClip clip)
        {
            if (clip == null || state.motion == clip)
                return;

            Undo.RecordObject(state, UndoName);
            state.motion = clip;
        }

        // A tree stored in the controller's asset (or made in memory with it), never one saved as an asset of its own
        // and shared with other controllers.
        static void DestroyOwned(AnimatorController controller, BlendTree tree)
        {
            if (tree == null)
                return;

            var owned = EditorUtility.IsPersistent(controller)
                ? AssetDatabase.GetAssetPath(tree) == AssetDatabase.GetAssetPath(controller) &&
                  !AssetDatabase.IsMainAsset(tree)
                : !EditorUtility.IsPersistent(tree);

            if (owned)
                Undo.DestroyObjectImmediate(tree);
        }
    }
}
