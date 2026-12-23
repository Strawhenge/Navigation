using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Maneuvers.Pivots
{
    interface IPivotProfile
    {
        // The pivot asset's ID, with the left-foot pivot asset's if the profile has one. Null when the profile has no
        // pivot asset; such profiles are ignored by the settings caches.
        FootVariantId? Id { get; }

        SerializedFloatRange SpeedRange { get; }

        IReadOnlyList<SerializedFloatRange> AngleRanges { get; }
    }
}
