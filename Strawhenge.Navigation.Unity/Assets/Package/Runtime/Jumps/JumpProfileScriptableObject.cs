using UnityEngine;
using Strawhenge.Common.Unity.Serialization;

namespace Strawhenge.Navigation.Unity
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Jump Profile")]
    public class JumpProfileScriptableObject : ScriptableObject, IJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] SerializedFloatRange _speedRange;

        FootVariantId? IJumpProfile.Id => FootVariantId.From(
            _jump != null ? _jump.Id : null,
            _leftFootPlantedJump != null ? _leftFootPlantedJump.Id : null);

        SerializedFloatRange IJumpProfile.SpeedRange => _speedRange;

        // Assigning or clearing the jump asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}
