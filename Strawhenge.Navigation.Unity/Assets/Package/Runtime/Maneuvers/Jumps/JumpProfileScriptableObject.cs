using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Common.Unity.Serialization.SerializedFloatRange;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Jump Profile")]
    public class JumpProfileScriptableObject : ScriptableObject, IJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [SerializeField, Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        FootVariantId? IJumpProfile.Id => FootVariantId.From(
            _jump != null ? _jump.Id : null,
            _leftFootPlantedJump != null ? _leftFootPlantedJump.Id : null);

        SerializedFloatRange IJumpProfile.SpeedRange => _speedRange;

        // Assigning or clearing the jump asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}