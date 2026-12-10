using System.Collections.Generic;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakeStrafeJumpProfile : IStrafeJumpProfile
    {
        public FakeStrafeJumpProfile(int? id, SerializedFloatRange speedRange, params SerializedFloatRange[] directionRanges)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
            DirectionRanges = directionRanges;
        }

        public FootVariantId? Id { get; private set; }
        public SerializedFloatRange SpeedRange { get; }
        public IReadOnlyList<SerializedFloatRange> DirectionRanges { get; }

        // The profile's left-foot version.
        public FakeStrafeJumpProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            // TODO Resolve warning from calling .Value without checking .HasValue
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
