using Strawhenge.Navigation.Unity.MovementSource;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    class FakeMovementSourceScript : MovementSourceScript
    {
        public FakeMovementSource Source { get; } = new();

        public override IMovementSource MovementSource => Source;
    }
}
