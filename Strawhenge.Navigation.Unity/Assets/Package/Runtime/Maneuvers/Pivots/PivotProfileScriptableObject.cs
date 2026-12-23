using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Pivots
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Pivot Profile")]
    public class PivotProfileScriptableObject : ScriptableObject, IPivotProfile
    {
        [SerializeField] PivotScriptableObject _pivot;

        [SerializeField, Tooltip(PivotProfileExtensions.LeftFootPlantedTooltip)]
        PivotScriptableObject _leftFootPlantedPivot;

        [SerializeField] SerializedFloatRange _speedRange;
        [SerializeField] SerializedFloatRange[] _angleRanges;

        FootVariantId? IPivotProfile.Id => FootVariantId.From(
            _pivot != null ? _pivot.Id : null,
            _leftFootPlantedPivot != null ? _leftFootPlantedPivot.Id : null);

        SerializedFloatRange IPivotProfile.SpeedRange => _speedRange;

        IReadOnlyList<SerializedFloatRange> IPivotProfile.AngleRanges =>
            _angleRanges ?? Array.Empty<SerializedFloatRange>();

        // Assigning or clearing the pivot asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}