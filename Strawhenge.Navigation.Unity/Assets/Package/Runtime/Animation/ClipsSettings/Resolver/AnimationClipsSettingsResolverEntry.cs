using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver
{
    [Serializable]
    class AnimationClipsSettingsResolverEntry
    {
        [SerializeField, Tooltip(
             "The controller these settings go with: the base controller, or one of its " +
             "AnimatorOverrideControllers.")]
        RuntimeAnimatorController _controller;

        [SerializeField, Tooltip(
             "What the controller's animation clips are like: how fast they move the character, " +
             "and their cycle timing.")]
        AnimationClipsSettingsScriptableObject _settings;

        internal AnimationClipsSettingsResolverEntry(
            RuntimeAnimatorController controller,
            AnimationClipsSettingsScriptableObject settings)
        {
            _controller = controller;
            _settings = settings;
        }

        // Required for serialization.
        AnimationClipsSettingsResolverEntry()
        {
        }

        public RuntimeAnimatorController Controller => _controller;

        public AnimationClipsSettingsScriptableObject Settings => _settings;
    }
}