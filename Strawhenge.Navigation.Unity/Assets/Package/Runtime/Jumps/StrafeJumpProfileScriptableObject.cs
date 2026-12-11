using System;
using System.Collections.Generic;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Strafe Jump Profile")]
    public class StrafeJumpProfileScriptableObject : ScriptableObject, IStrafeJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)] 
        [SerializeField]
        JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        [Tooltip(StrafeJumpProfileExtensions.DirectionRangesTooltip)] 
        [SerializeField]
        SerializedFloatRange[] _directionRanges;

        FootVariantId? IStrafeJumpProfile.Id => FootVariantId.From(
            _jump != null ? _jump.Id : null,
            _leftFootPlantedJump != null ? _leftFootPlantedJump.Id : null);

        SerializedFloatRange IStrafeJumpProfile.SpeedRange => _speedRange;

        IReadOnlyList<SerializedFloatRange> IStrafeJumpProfile.DirectionRanges =>
            _directionRanges ?? Array.Empty<SerializedFloatRange>();

        // Assigning or clearing the jump asset, or the direction ranges, changes whether settings include
        // this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}