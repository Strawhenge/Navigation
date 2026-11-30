using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Pivot Profile")]
    public class PivotProfileScriptableObject : ScriptableObject, IPivotProfile
    {
        [SerializeField] PivotScriptableObject _pivot;

        [Tooltip(PivotProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] PivotScriptableObject _leftFootPlantedPivot;

        [SerializeField] ValueRange _speedRange;
        [SerializeField] ValueRange[] _angleRanges;

        public FootVariantId? Id => FootVariantId.From(_pivot, _leftFootPlantedPivot);

        public ValueRange SpeedRange => _speedRange;

        public IReadOnlyList<ValueRange> AngleRanges => _angleRanges ?? Array.Empty<ValueRange>();

        // Assigning or clearing the pivot asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}
