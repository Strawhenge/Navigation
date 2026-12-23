using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    [Serializable]
    class SerializedStrafeJumpProfile : IStrafeJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        [Tooltip(StrafeJumpProfileExtensions.DirectionRangesTooltip)]
        [SerializeField] SerializedFloatRange[] _directionRanges;

        FootVariantId? IStrafeJumpProfile.Id => FootVariantId.From(
            _jump != null ? _jump.Id : null,
            _leftFootPlantedJump != null ? _leftFootPlantedJump.Id : null);

        SerializedFloatRange IStrafeJumpProfile.SpeedRange => _speedRange;

        IReadOnlyList<SerializedFloatRange> IStrafeJumpProfile.DirectionRanges => _directionRanges ?? Array.Empty<SerializedFloatRange>();
    }
}
