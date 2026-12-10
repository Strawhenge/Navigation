using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity.Tests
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
            // TODO Resolve warning from calling .Value without checking .HasValue
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
