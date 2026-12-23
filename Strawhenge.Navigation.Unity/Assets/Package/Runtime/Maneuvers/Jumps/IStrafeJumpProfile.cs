using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    // A jump played while strafing. Matched on speed and on the direction of the jump relative to the
    // character's facing, as a strafing character can move any way.
    interface IStrafeJumpProfile
    {
        // The jump asset's ID, with the left-foot jump asset's if the profile has one. Null when the profile has no
        // jump asset; such profiles are ignored by the settings caches.
        FootVariantId? Id { get; }

        SerializedFloatRange SpeedRange { get; }

        // Signed angles in degrees from the character's facing to the direction of the jump: 0 forward,
        // 90 right, -90 left, ±180 back. Standing still counts as 0. Empty never matches; such profiles are
        // ignored by the settings caches.
        IReadOnlyList<SerializedFloatRange> DirectionRanges { get; }
    }
}
