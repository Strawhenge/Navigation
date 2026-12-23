using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Strafe Jump Profile")]
    public class StrafeJumpProfileScriptableObject : ScriptableObject, IStrafeJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [SerializeField, Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        [SerializeField, Tooltip(StrafeJumpProfileExtensions.DirectionRangesTooltip)]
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