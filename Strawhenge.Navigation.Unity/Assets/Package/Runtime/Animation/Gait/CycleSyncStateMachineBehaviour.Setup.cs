namespace Strawhenge.Navigation.Unity.Animation.Gait
{
    // Test hooks.
    public partial class CycleSyncStateMachineBehaviour
    {
        internal void Set(CycleSyncState state, float phaseShift)
        {
            _state = state;
            _phaseShift = phaseShift;
        }
    }
}
