using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    [Serializable]
    class SerializedPivotCycleOffset : IPivotCycleOffset
    {
        [Tooltip("The pivot, as played: a pivot's left-foot version is its own asset, with its own entry.")]
        [SerializeField] PivotScriptableObject _pivot;

        [Tooltip("Where Locomotion's walk and run cycle picks up after this pivot (0 to 1).")]
        [SerializeField, Range(0f, 1f)] float _cycleOffset;

        // Not _pivot?.Id: '?.' skips Unity's null check, so a missing asset could count as assigned.
        public int? PivotId => _pivot != null ? _pivot.Id : null;

        public float CycleOffset => _cycleOffset;
    }
}
