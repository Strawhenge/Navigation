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

        int? ILandingProfile.Id => _landing != null ? _landing.Id : null;

        SerializedFloatRange ILandingProfile.FallDistanceRange => _fallDistanceRange;

        SerializedFloatRange ILandingProfile.SpeedRange => _speedRange;
    }
}