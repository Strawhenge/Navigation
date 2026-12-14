using Strawhenge.Navigation.Unity.MovementSource;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation
{
    // Test hooks. Call them before Awake (while the GameObject is inactive); Awake keeps what was set.
    public partial class MovementAnimationSyncScript
    {
        ILogger _loggerOverride;
        bool _hasRightFootPlantedOverride;
        bool? _rightFootPlantedOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        // In place of the planted foot tracked from the skeleton, which a test Animator doesn't have. Null: not known.
        // Can be called at any time.
        internal void SetRightFootPlanted(bool? rightFootPlanted)
        {
            _hasRightFootPlantedOverride = true;
            _rightFootPlantedOverride = rightFootPlanted;
        }

        internal void SetMovementSourceManager(MovementSourceManagerScript movementSourceManager) =>
            _movementSourceManager = movementSourceManager;

        internal void SetAnimator(Animator animator) => _animator = animator;

        // Can be called at any time.
        internal void SetStrafeLegsBlendTime(float blendTime) => _strafeLegsBlendTime = blendTime;
    }
}
