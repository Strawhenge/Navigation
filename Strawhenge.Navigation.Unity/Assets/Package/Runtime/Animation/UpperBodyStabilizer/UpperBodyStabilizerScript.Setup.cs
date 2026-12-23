using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.AnimatorLayers;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation.UpperBodyStabilizer
{
    // Test hooks. Call them before Awake (while the GameObject is inactive); Awake keeps what was set.
    public sealed partial class UpperBodyStabilizerScript
    {
        IAnimatorLayerList _layersOverride;
        ILogger _loggerOverride;

        internal void SetAnimator(Animator animator) => _animator = animator;

        internal void SetLayers(IAnimatorLayerList layers) => _layersOverride = layers;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        // In place of the Animator's bones, which a test Animator doesn't have.
        internal void SetBones(Transform hips, Transform spine)
        {
            _hips = hips;
            _spine = spine;
        }

        // Can be called at any time.
        internal void SetStabilization(float strength, float smoothingTime)
        {
            _strength = strength;
            _smoothingTime = smoothingTime;
        }
    }
}
