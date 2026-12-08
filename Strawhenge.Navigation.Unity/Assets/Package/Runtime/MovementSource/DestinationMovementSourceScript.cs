using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    public partial class DestinationMovementSourceScript : MovementSourceScript
    {
        [SerializeField] DestinationScript _destination;

        IMovementSource _movementSource;

        public override IMovementSource MovementSource => _movementSource ??= Create();

        // Found beside this, or in its parents, if not set. Without one, it never moves the character.
        IMovementSource Create()
        {
            ParentComponentRefHelper.EnsureParentComponent(ref _destination, nameof(_destination), this);

            return _destination != null
                ? new DestinationMovementSource(_destination.DestinationController)
                : NullMovementSource.Instance;
        }
    }
}