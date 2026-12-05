using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity.Tests
{
    sealed class FakeLandingProfile : ILandingProfile
    {
        public FakeLandingProfile(int id, SerializedFloatRange fallDistanceRange, SerializedFloatRange speedRange)
        {
            Id = id;
            FallDistanceRange = fallDistanceRange;
            SpeedRange = speedRange;
        }

        public int? Id { get; }
        public SerializedFloatRange FallDistanceRange { get; }
        public SerializedFloatRange SpeedRange { get; }
    }
}
