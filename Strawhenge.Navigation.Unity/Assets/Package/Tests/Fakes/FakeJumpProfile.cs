using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using System;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    sealed class FakeJumpProfile : IJumpProfile
    {
        public FakeJumpProfile(int? id, SerializedFloatRange speedRange)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
        }

        public FootVariantId? Id { get; private set; }
        public SerializedFloatRange SpeedRange { get; }

        // The profile's left-foot version.
        public FakeJumpProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            if (Id is not FootVariantId id)
                throw new InvalidOperationException("The profile needs an ID before its left-foot version.");

            Id = new FootVariantId(id.Id, leftFootPlantedId);
            return this;
        }
    }
}
