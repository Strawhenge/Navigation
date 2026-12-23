using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Landings
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Landing Profile")]
    public class LandingProfileScriptableObject : ScriptableObject, ILandingProfile
    {
        [SerializeField] LandingScriptableObject _landing;
        [SerializeField] SerializedFloatRange _fallDistanceRange;
        [SerializeField] SerializedFloatRange _speedRange;

        int? ILandingProfile.Id => _landing != null ? _landing.Id : null;

        SerializedFloatRange ILandingProfile.FallDistanceRange => _fallDistanceRange;

        SerializedFloatRange ILandingProfile.SpeedRange => _speedRange;

        // Assigning or clearing the landing asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}