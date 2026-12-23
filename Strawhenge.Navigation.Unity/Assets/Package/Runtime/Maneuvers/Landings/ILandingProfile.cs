using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;

namespace Strawhenge.Navigation.Unity.Maneuvers.Landings
{
    interface ILandingProfile
    {
        // Null when the profile has no landing asset; such profiles are ignored by the settings caches.
        int? Id { get; }

        SerializedFloatRange FallDistanceRange { get; }

        SerializedFloatRange SpeedRange { get; }
    }
}