using System;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    class SerializedJumpProfile : IJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        FootVariantId? IJumpProfile.Id => FootVariantId.From(
            _jump != null ? _jump.Id : null,
            _leftFootPlantedJump != null ? _leftFootPlantedJump.Id : null);

        SerializedFloatRange IJumpProfile.SpeedRange => _speedRange;
    }
}
