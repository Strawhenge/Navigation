using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Jump Profile")]
    public class JumpProfileScriptableObject : ScriptableObject, IJumpProfile
    {
        [SerializeField] JumpScriptableObject _jump;

        [Tooltip(JumpProfileExtensions.LeftFootPlantedTooltip)]
        [SerializeField] JumpScriptableObject _leftFootPlantedJump;

        [SerializeField] ValueRange _speedRange;

        public FootVariantId? Id => FootVariantId.From(_jump, _leftFootPlantedJump);

        public ValueRange SpeedRange => _speedRange;

        // Assigning or clearing the jump asset changes whether settings include this profile.
        void OnValidate() => CachedLocomotionSettings.Invalidate();
    }
}
