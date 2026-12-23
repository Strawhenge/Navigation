using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.AnimatorLayers;
using Strawhenge.Common.Unity.Serialization.SerializedSource;
using System.Collections.Generic;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation.UpperBodyStabilizer
{
    // Steadies the upper body while a masked layer (an upper body emote, carrying something) plays over the movement.
    // In a run the spine twists against the pelvis, which keeps the chest and head steady. A layer whose mask has the
    // body but not the root replaces that spine, while the pelvis still swings with the run, so the whole upper body
    // shakes. This takes the pelvis' swing back out at the spine. The pelvis and legs are left as they are.
    //
    // Optional. Can go anywhere on the character, like MovementAnimationSyncScript, and works without it. Runs before
    // other scripts' LateUpdate, so whatever follows the hands there sees the steadied pose.
    [DefaultExecutionOrder(-100)]
    public sealed partial class UpperBodyStabilizerScript : MonoBehaviour
    {
        [Tooltip("The character's Animator (humanoid). If not set, the one on this GameObject, else one found below " +
                 "this or under the character's root.")]
        [SerializeField] Animator _animator;

        [Tooltip("The Animator's layers that replace the spine but not the pelvis. Their states that play nothing " +
                 "must have no motion, as that's how it's known whether a layer is playing something.")]
        [SerializeField] SerializedSource<
            IAnimatorLayerList,
            AnimatorLayerList,
            AnimatorLayersListScriptableObject> _layers;

        [Tooltip("How much of the pelvis' swing to take out: 0 for none, 1 for all of it.")]
        [SerializeField, Range(0f, 1f)] float _strength = 0.8f;

        [Tooltip("About how long (seconds) the pelvis' rotation is averaged over, to tell its swing from its lean. " +
                 "Longer is steadier, but slower to follow a change of lean.")]
        [SerializeField, Min(0.01f)] float _smoothingTime = 0.5f;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        readonly PelvisSwingFilter _pelvisSwing = new();
        readonly List<int> _layerIndices = new();
        readonly HashSet<string> _missingLayers = new();

        ILogger _warningLogger;
        IReadOnlyList<string> _layerNames;
        Transform _hips;
        Transform _spine;

        // The controller the layer indices are for.
        RuntimeAnimatorController _controller;

        // The spine's local rotation as it was animated, and as this last left it; null when it was left alone.
        Quaternion _animatedRotation;
        Quaternion? _stabilizedRotation;

        void Awake()
        {
            _warningLogger = _loggerOverride ?? (_logger != null
                ? _logger.Logger
                : new UnityLogger(gameObject));

            // Nothing to steady: stays off, so LateUpdate never runs.
            if (!TryResolveLayerNames() || !TryResolveAnimator() || !TryResolveBones())
                enabled = false;
        }

        void OnDisable() => ResetStabilization();

        void LateUpdate()
        {
            // E.g. ragdolled.
            if (!_animator.isActiveAndEnabled)
            {
                ResetStabilization();
                return;
            }

            CheckControllerChanged();
            RestoreIfNotAnimated();

            var character = _animator.transform.rotation;
            var pelvis = Quaternion.Inverse(character) * _hips.rotation;

            // Every frame, so the average is ready when a layer starts playing.
            var correction = _pelvisSwing.Update(pelvis, _smoothingTime, Time.deltaTime);

            var weight = GetPlayingWeight() * _strength;
            if (weight <= 0f)
                return;

            correction = Quaternion.Slerp(Quaternion.identity, correction, weight);

            _animatedRotation = _spine.localRotation;
            _spine.rotation = character * correction * Quaternion.Inverse(character) * _spine.rotation;

            // Read back, as Unity may not keep exactly what it's given.
            _stabilizedRotation = _spine.localRotation;
        }

        // The Animator doesn't pose the skeleton every frame (culled, or updated with physics). The spine is then
        // still as this left it, and correcting it again would add up, so put back what was animated first.
        void RestoreIfNotAnimated()
        {
            if (_stabilizedRotation is Quaternion stabilized && _spine.localRotation.Equals(stabilized))
                _spine.localRotation = _animatedRotation;

            _stabilizedRotation = null;
        }

        void ResetStabilization()
        {
            _pelvisSwing.Reset();
            _stabilizedRotation = null;
        }

        // How far the layers are into playing something, from 0 to 1.
        float GetPlayingWeight()
        {
            var weight = 0f;

            foreach (var layer in _layerIndices)
                weight = Mathf.Max(weight, GetPlayingAmount(layer) * _animator.GetLayerWeight(layer));

            return weight;
        }

        // 0 in a state with no motion, 1 in one with, and following the transition between them.
        float GetPlayingAmount(int layer)
        {
            var current = _animator.GetCurrentAnimatorClipInfoCount(layer) > 0 ? 1f : 0f;

            if (!_animator.IsInTransition(layer))
                return current;

            var next = _animator.GetNextAnimatorClipInfoCount(layer) > 0 ? 1f : 0f;
            return Mathf.Lerp(current, next, _animator.GetAnimatorTransitionInfo(layer).normalizedTime);
        }

        // Another controller can have its layers in other places. Here rather than in Awake for the first one too, as
        // the Animator may not be ready to give its layers by then.
        void CheckControllerChanged()
        {
            if (_animator.runtimeAnimatorController == _controller)
                return;

            _controller = _animator.runtimeAnimatorController;
            _layerIndices.Clear();

            if (_controller == null)
                return;

            foreach (var layerName in _layerNames)
            {
                var layer = _animator.GetLayerIndex(layerName);

                if (layer >= 0)
                    _layerIndices.Add(layer);
                else if (_missingLayers.Add(layerName))
                    _warningLogger.LogWarning(
                        $"Animator controller '{_controller.name}' has no layer '{layerName}' - " +
                        "the upper body won't be steadied for it.");
            }
        }

        bool TryResolveLayerNames()
        {
            var layers = _layersOverride;

            if ((layers != null || _layers.TryGetValue(out layers)) && layers.LayerNames.Count > 0)
            {
                _layerNames = layers.LayerNames;
                return true;
            }

            _warningLogger.LogWarning($"'{nameof(_layers)}' has no layers - the upper body won't be steadied.");
            return false;
        }

        // As MovementAnimationSyncScript finds its Animator: set, or on this GameObject, without a warning. Else below
        // this, or anywhere under the character's root (the motor's or NavMeshAgent's GameObject).
        bool TryResolveAnimator()
        {
            if (_animator == null)
                TryGetComponent(out _animator);

            if (_animator != null)
                return true;

            _warningLogger.LogWarning($"'{nameof(_animator)}' not set - locating in the character.");

            _animator = GetComponentInChildren<Animator>(includeInactive: true);

            if (_animator == null && CharacterRoot.Find(this).HasSome(out var root))
                _animator = root.GetComponentInChildren<Animator>(includeInactive: true);

            if (_animator != null)
                return true;

            _warningLogger.LogError(
                $"'{nameof(Animator)}' not found in the character - the upper body won't be steadied.");
            return false;
        }

        // Only humanoid rigs say which bones these are.
        bool TryResolveBones()
        {
            if (_hips != null && _spine != null)
                return true;

            if (_animator.isHuman)
            {
                _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
                _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            }

            if (_hips != null && _spine != null)
                return true;

            _warningLogger.LogWarning(
                $"Animator '{_animator.name}' has no humanoid hips and spine - the upper body won't be steadied.");
            return false;
        }
    }
}
