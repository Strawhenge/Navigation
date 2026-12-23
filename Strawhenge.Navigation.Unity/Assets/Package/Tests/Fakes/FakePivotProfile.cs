using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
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
            if (Id is not FootVariantId id)
                throw new InvalidOperationException("The profile needs an ID before its left-foot version.");

            Id = new FootVariantId(id.Id, leftFootPlantedId);
            return this;
        }
    }
}
