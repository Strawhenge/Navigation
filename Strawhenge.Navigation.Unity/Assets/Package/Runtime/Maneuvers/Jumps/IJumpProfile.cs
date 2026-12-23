using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    // A jump played while not strafing. A non-strafing character faces the way it's going, so there's no
    // direction to match on.
    interface IJumpProfile
    {
        // The jump asset's ID, with the left-foot jump asset's if the profile has one. Null when the profile has no
        // jump asset; such profiles are ignored by the settings caches.
        FootVariantId? Id { get; }

        SerializedFloatRange SpeedRange { get; }
    }
}
