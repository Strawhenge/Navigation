using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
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
