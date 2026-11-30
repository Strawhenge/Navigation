using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    public class SerializedPivotProfile : IPivotProfile
    {
        [SerializeField] PivotScriptableObject _pivot;

        [Tooltip(PivotProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] PivotScriptableObject _leftFootPlantedPivot;

        [SerializeField] ValueRange _speedRange;
        [SerializeField] ValueRange[] _angleRanges;

        public FootVariantId? Id => FootVariantId.From(_pivot, _leftFootPlantedPivot);

        public ValueRange SpeedRange => _speedRange;

        public IReadOnlyList<ValueRange> AngleRanges => _angleRanges ?? Array.Empty<ValueRange>();
    }
}