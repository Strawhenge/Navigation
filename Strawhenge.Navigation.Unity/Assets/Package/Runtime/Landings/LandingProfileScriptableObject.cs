using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Landing Profile")]
    public class LandingProfileScriptableObject : ScriptableObject, ILandingProfile
    {
        [SerializeField] LandingScriptableObject _landing;
        [SerializeField] SerializedFloatRange _fallDistanceRange;
        [SerializeField] SerializedFloatRange _speedRange;

        public int? Id => _landing != null ? _landing.Id : null;

        public SerializedFloatRange FallDistanceRange => _fallDistanceRange;

        public SerializedFloatRange SpeedRange => _speedRange;

        // Assigning or clearing the landing asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}