using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    public class SerializedStrafeJumpProfile : IStrafeJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] ValueRange _speedRange;

        [Tooltip(StrafeJumpProfileExtensions.DirectionRangesTooltip)]
        [SerializeField] ValueRange[] _directionRanges;

        public FootVariantId? Id => FootVariantId.From(_jump, _leftFootPlantedJump);

        public ValueRange SpeedRange => _speedRange;

        public IReadOnlyList<ValueRange> DirectionRanges => _directionRanges ?? Array.Empty<ValueRange>();
    }
}
