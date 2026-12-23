using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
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
            if (Id is not FootVariantId id)
                throw new InvalidOperationException("The profile needs an ID before its left-foot version.");

            Id = new FootVariantId(id.Id, leftFootPlantedId);
            return this;
        }
    }
}
