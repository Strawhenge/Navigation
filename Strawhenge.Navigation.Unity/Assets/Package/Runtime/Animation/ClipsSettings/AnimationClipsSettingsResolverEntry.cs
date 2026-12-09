using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    public class AnimationClipsSettingsResolverEntry
    {
        [Tooltip("The controller these settings go with: the base controller, or one of its " +
                 "AnimatorOverrideControllers.")]
        [SerializeField] RuntimeAnimatorController _controller;

        [Tooltip("What the controller's animation clips are like: how fast they move the character, and their " +
                 "cycle timing.")]
        [SerializeField] AnimationClipsSettingsScriptableObject _settings;

        public AnimationClipsSettingsResolverEntry()
        {
        }

        internal AnimationClipsSettingsResolverEntry(
            RuntimeAnimatorController controller,
            AnimationClipsSettingsScriptableObject settings)
        {
            _controller = controller;
            _settings = settings;
        }

        public RuntimeAnimatorController Controller => _controller;

        public AnimationClipsSettingsScriptableObject Settings => _settings;
    }
}
