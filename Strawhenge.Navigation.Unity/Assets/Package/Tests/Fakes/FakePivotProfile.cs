using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakePivotProfile : IPivotProfile
    {
        public FakePivotProfile(int? id, ValueRange speedRange, params ValueRange[] angleRanges)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
            AngleRanges = angleRanges;
        }

        public FootVariantId? Id { get; private set; }
        public ValueRange SpeedRange { get; }
        public IReadOnlyList<ValueRange> AngleRanges { get; }

        // The profile's left-foot version.
        public FakePivotProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
