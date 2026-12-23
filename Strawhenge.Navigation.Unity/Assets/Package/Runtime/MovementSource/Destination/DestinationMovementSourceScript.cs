using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.MovementSource.Destination
{
    public partial class DestinationMovementSourceScript : MovementSourceScript
    {
        // For the character setup tool, which sets them.
        internal const string DestinationFieldName = nameof(_destination);
        internal const string LoggerFieldName = nameof(_logger);

        [SerializeField] DestinationScript _destination;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        IMovementSource _movementSource;

        public override IMovementSource MovementSource => _movementSource ??= Create();

        ILogger Logger => _loggerOverride ?? (_logger != null ? _logger.Logger : new UnityLogger(gameObject));

        // Found beside this, or in its parents, if not set. Without one, it never moves the character.
        IMovementSource Create()
        {
            ComponentRefHelper.EnsureHierarchyOrParentComponent(ref _destination, nameof(_destination), this, Logger);

            return _destination != null
                ? new DestinationMovementSource(_destination.DestinationController)
                : NullMovementSource.Instance;
        }
    }
}