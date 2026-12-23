using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Locomotion;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.MovementSource.Locomotion
{
    public partial class LocomotionMovementSourceScript : MovementSourceScript
    {
        // For the character setup tool, which sets them.
        internal const string LocomotionFieldName = nameof(_locomotion);
        internal const string LoggerFieldName = nameof(_logger);

        [SerializeField] LocomotionScript _locomotion;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        IMovementSource _movementSource;

        public override IMovementSource MovementSource => _movementSource ??= Create();

        ILogger Logger => _loggerOverride ?? (_logger != null ? _logger.Logger : new UnityLogger(gameObject));

        // Found beside this, or in its parents, if not set. Without one, it never moves the character.
        IMovementSource Create()
        {
            ComponentRefHelper.EnsureHierarchyOrParentComponent(ref _locomotion, nameof(_locomotion), this, Logger);

            return _locomotion != null
                ? new LocomotionMovementSource(_locomotion.LocomotionController)
                : NullMovementSource.Instance;
        }
    }
}