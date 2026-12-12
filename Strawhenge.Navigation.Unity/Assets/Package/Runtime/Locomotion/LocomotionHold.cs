namespace Strawhenge.Navigation.Unity.Locomotion
{
    // A hold on a LocomotionController (LocomotionController.Hold). Release it when whatever is moving the
    // character has finished, including when its holder is disabled or destroyed: one that's never released keeps
    // locomotion held.
    public sealed class LocomotionHold
    {
        readonly LocomotionController _controller;

        internal LocomotionHold(LocomotionController controller, bool useGravity)
        {
            _controller = controller;
            UseGravity = useGravity;
        }

        // False: whatever moves the character owns its height too.
        public bool UseGravity { get; }

        public bool IsReleased { get; private set; }

        // Releasing again does nothing.
        public void Release()
        {
            if (IsReleased)
                return;

            IsReleased = true;
            _controller.Release(this);
        }
    }
}
