using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Landings
{
    [Serializable]
    class SerializedLandingProfile : ILandingProfile
    {
        [SerializeField] LandingScriptableObject _landing;
        [SerializeField] SerializedFloatRange _fallDistanceRange;
        [SerializeField] SerializedFloatRange _speedRange;

        int? ILandingProfile.Id => _landing != null ? _landing.Id : null;

        SerializedFloatRange ILandingProfile.FallDistanceRange => _fallDistanceRange;

        SerializedFloatRange ILandingProfile.SpeedRange => _speedRange;
    }
}