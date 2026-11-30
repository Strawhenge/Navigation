using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakeStrafeJumpProfile : IStrafeJumpProfile
    {
        public FakeStrafeJumpProfile(int? id, ValueRange speedRange, params ValueRange[] directionRanges)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
            DirectionRanges = directionRanges;
        }

        public FootVariantId? Id { get; private set; }
        public ValueRange SpeedRange { get; }
        public IReadOnlyList<ValueRange> DirectionRanges { get; }

        // The profile's left-foot version.
        public FakeStrafeJumpProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
