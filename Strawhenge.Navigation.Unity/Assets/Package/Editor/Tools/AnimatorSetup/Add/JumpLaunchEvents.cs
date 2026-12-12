using Strawhenge.Navigation.Unity.Animation;
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // The OnJumpLaunch animation event a jump wind-up's clip needs: the MovementAnimationRelayScript that
    // MovementAnimationSyncScript adds to the Animator's GameObject launches the jump when it fires. Without it the
    // jump waits for the Animator wait timeout.
    static class JumpLaunchEvents
    {
        public const string FunctionName = nameof(MovementAnimationRelayScript.OnJumpLaunch);

        public static bool Has(AnimationClip clip) =>
            AnimationUtility.GetAnimationEvents(clip).Any(x => x.functionName == FunctionName);

        // Adds the event at a point in the clip (0 to 1). A clip imported from a model file gets it through the
        // importer's clip settings (so it survives reimports); any other clip directly. True, with why, if it
        // couldn't be added.
        public static bool HasProblemAdding(AnimationClip clip, float normalizedTime, out string problem)
        {
            normalizedTime = Mathf.Clamp01(normalizedTime);

            var path = AssetDatabase.GetAssetPath(clip);

            if (AssetImporter.GetAtPath(path) is ModelImporter importer)
            {
                problem = AddToModelClip(importer, clip, normalizedTime);
                return problem != null;
            }

            var events = AnimationUtility.GetAnimationEvents(clip)
                .Append(new AnimationEvent { functionName = FunctionName, time = normalizedTime * clip.length })
                .OrderBy(x => x.time)
                .ToArray();

            Undo.RecordObject(clip, "Add " + FunctionName);
            AnimationUtility.SetAnimationEvents(clip, events);
            EditorUtility.SetDirty(clip);

            problem = null;
            return false;
        }

        // A model's clip events are in its importer's clip settings, with times from 0 to 1. Returns why it couldn't,
        // or null.
        static string AddToModelClip(ModelImporter importer, AnimationClip clip, float normalizedTime)
        {
            var clips = importer.clipAnimations;
            if (clips.Length == 0)
                clips = importer.defaultClipAnimations;

            var index = Array.FindIndex(clips, x => x.name == clip.name);
            if (index < 0)
                return $"'{clip.name}' wasn't found in its model's import settings ('{importer.assetPath}').";

            clips[index].events = clips[index].events
                .Append(new AnimationEvent { functionName = FunctionName, time = normalizedTime })
                .OrderBy(x => x.time)
                .ToArray();

            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            return null;
        }
    }
}
