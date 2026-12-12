using Strawhenge.Navigation.Unity.Animation.ClipsSettings;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    sealed class FakePivotCycleOffset : IPivotCycleOffset
    {
        public FakePivotCycleOffset(int? pivotId, float cycleOffset)
        {
            PivotId = pivotId;
            CycleOffset = cycleOffset;
        }

        public int? PivotId { get; }
        public float CycleOffset { get; }
    }
}
