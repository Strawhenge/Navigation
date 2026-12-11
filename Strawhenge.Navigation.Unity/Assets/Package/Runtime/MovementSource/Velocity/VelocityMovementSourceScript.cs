using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource.Velocity
{
    // Base for a script that's a velocity-only movement source (see VelocityMovementSource): implement Velocity, and
    // call Activate / Deactivate as whatever moves the character starts and stops, typically from its events.
    public abstract class VelocityMovementSourceScript : MovementSourceScript
    {
        VelocityMovementSource _movementSource;

        public sealed override IMovementSource MovementSource => Source;

        // Read while active, as often as the velocity is: it mustn't allocate or throw.
        protected abstract Vector3 Velocity { get; }

        VelocityMovementSource Source => _movementSource ??= new VelocityMovementSource(() => Velocity);

        protected void Activate() => Source.Activate();

        protected void Deactivate() => Source.Deactivate();
    }
}