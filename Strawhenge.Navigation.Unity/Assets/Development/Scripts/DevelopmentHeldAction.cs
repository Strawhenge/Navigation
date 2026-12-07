using System;
using UnityEngine;

namespace Development
{
    // A full-body action that moves the character by root motion, as an emote or attack would in a game: performing
    // it holds Locomotion (and pauses Destination) until its Animator state exits.
    [Serializable]
    public class DevelopmentHeldAction
    {
        [Tooltip("Shown on the inspector's button.")]
        [SerializeField] string _name;

        [Tooltip("The Animator trigger that starts it.")]
        [SerializeField] string _trigger;

        [Tooltip("Off when the clip's root motion moves the character up and down itself (a backflip, say).")]
        [SerializeField] bool _useGravity = true;

        public string Name => string.IsNullOrEmpty(_name) ? _trigger : _name;

        public string Trigger => _trigger;

        public bool UseGravity => _useGravity;
    }
}
