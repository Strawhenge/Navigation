namespace Strawhenge.Navigation.Unity.Destination
{
    // A pause held on a DestinationController (DestinationController.Pause). Release it when the reason ends,
    // including when its holder is disabled or destroyed: one that's never released keeps trips paused.
    public sealed class DestinationPause
    {
        readonly DestinationController _controller;

        internal DestinationPause(DestinationController controller)
        {
            _controller = controller;
        }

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
