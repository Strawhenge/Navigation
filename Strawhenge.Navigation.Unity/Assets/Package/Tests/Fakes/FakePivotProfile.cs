using System.Collections.Generic;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakePivotProfile : IPivotProfile
    {
        public FakePivotProfile(int? id, SerializedFloatRange speedRange, params SerializedFloatRange[] angleRanges)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
            AngleRanges = angleRanges;
        }

        public FootVariantId? Id { get; private set; }
        public SerializedFloatRange SpeedRange { get; }
        public IReadOnlyList<SerializedFloatRange> AngleRanges { get; }

        // The profile's left-foot version.
        public FakePivotProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            // TODO Resolve warning from calling .Value without checking .HasValue
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
