using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Pivots
{
    [Serializable]
    class SerializedPivotProfile : IPivotProfile
    {
        [SerializeField] PivotScriptableObject _pivot;

        [Tooltip(PivotProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] PivotScriptableObject _leftFootPlantedPivot;

        [SerializeField] SerializedFloatRange _speedRange;
        [SerializeField] SerializedFloatRange[] _angleRanges;

        FootVariantId? IPivotProfile.Id => FootVariantId.From(
            _pivot != null ? _pivot.Id : null,
            _leftFootPlantedPivot != null ? _leftFootPlantedPivot.Id : null);

        SerializedFloatRange IPivotProfile.SpeedRange => _speedRange;

        IReadOnlyList<SerializedFloatRange> IPivotProfile.AngleRanges => _angleRanges ?? Array.Empty<SerializedFloatRange>();
    }
}