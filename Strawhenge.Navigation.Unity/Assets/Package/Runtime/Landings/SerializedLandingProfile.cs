using System;
using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity
{
    [Serializable]
    public class SerializedLandingProfile : ILandingProfile
    {
        [SerializeField] LandingScriptableObject _landing;
        [SerializeField] SerializedFloatRange _fallDistanceRange;
        [SerializeField] SerializedFloatRange _speedRange;

        public int? Id => _landing != null ? _landing.Id : null;

        public SerializedFloatRange FallDistanceRange => _fallDistanceRange;

        public SerializedFloatRange SpeedRange => _speedRange;
    }
}