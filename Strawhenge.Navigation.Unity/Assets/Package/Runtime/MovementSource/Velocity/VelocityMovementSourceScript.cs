using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource.Velocity
{
    // Base for a script that's a velocity-only movement source (see VelocityMovementSource): implement Velocity, and
    // call Activate / Deactivate as whatever moves the character starts and stops, typically from its events.
    public abstract class VelocityMovementSourceScript : MovementSourceScript
    {
        VelocityMovementSource _movementSource;

        public sealed override IMovementSource MovementSource => Source;

        // In world space. Read while active, as often as the velocity is: it mustn't allocate or throw.
        protected abstract Vector3 Velocity { get; }

        // Whether the character can move in a direction it isn't facing (being pushed backwards, say), so its
        // animation follows the velocity's direction relative to its facing. Otherwise only the speed counts, and it
        // walks or runs forwards. Read while active, so it can change: it mustn't allocate or throw.
        protected virtual bool IsStrafing => false;

        VelocityMovementSource Source => _movementSource ??=
            new VelocityMovementSource(() => Velocity, () => IsStrafing);

        protected void Activate() => Source.Activate();

        protected void Deactivate() => Source.Deactivate();
    }
}