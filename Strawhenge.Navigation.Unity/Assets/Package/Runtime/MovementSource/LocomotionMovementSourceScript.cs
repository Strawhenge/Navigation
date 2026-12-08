using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    public class LocomotionMovementSourceScript : MovementSourceScript
    {
        [SerializeField] LocomotionScript _locomotion;

        IMovementSource _movementSource;

        public override IMovementSource MovementSource => _movementSource ??= Create();

        // Found beside this, or in its parents, if not set. Without one, it never moves the character.
        IMovementSource Create()
        {
            ParentComponentRefHelper.EnsureParentComponent(ref _locomotion, nameof(_locomotion), this);

            return _locomotion != null
                ? new LocomotionMovementSource(_locomotion.LocomotionController)
                : NullMovementSource.Instance;
        }
    }
}