namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakeJumpProfile : IJumpProfile
    {
        public FakeJumpProfile(int? id, ValueRange speedRange)
        {
            Id = id is int value ? new FootVariantId(value) : null;
            SpeedRange = speedRange;
        }

        public FootVariantId? Id { get; private set; }
        public ValueRange SpeedRange { get; }

        // The profile's left-foot version.
        public FakeJumpProfile WithLeftFootPlanted(int leftFootPlantedId)
        {
            Id = new FootVariantId(Id.Value.Id, leftFootPlantedId);
            return this;
        }
    }
}
