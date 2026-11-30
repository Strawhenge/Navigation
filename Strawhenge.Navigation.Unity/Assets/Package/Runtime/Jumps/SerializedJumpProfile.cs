using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    public class SerializedJumpProfile : IJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] ValueRange _speedRange;

        public FootVariantId? Id => FootVariantId.From(_jump, _leftFootPlantedJump);

        public ValueRange SpeedRange => _speedRange;
    }
}
