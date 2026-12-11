using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Restrictions
{
    // Test hooks. Call them before Awake (while the GameObject is inactive), or Awake finds the references itself.
    public sealed partial class MovementRestrictionsScript
    {
        ILogger _loggerOverride;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;

        internal void SetLocomotion(LocomotionScript locomotion) => _locomotion = locomotion;

        internal void SetDestination(DestinationScript destination) => _destination = destination;

        internal void SetAnimator(Animator animator) => _animator = animator;
    }
}