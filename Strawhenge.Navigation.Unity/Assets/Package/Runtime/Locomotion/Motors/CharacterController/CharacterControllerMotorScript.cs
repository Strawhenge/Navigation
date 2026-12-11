using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    // Moves the character with the CharacterController on this GameObject (the character's root).
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterControllerMotorScript : CharacterMotorScript, ICharacterControllerMotorSettings
    {
        [Tooltip("The least vertical speed (negative) applied while grounded, so the CharacterController stays grounded. Moving pushes harder, enough to follow slopes up to the CharacterController's Slope Limit.")]
        [SerializeField] float _groundedPush = -2f;

        ICharacterMotor _motor;

        // Created on first use, as LocomotionScript asks for it in its Awake.
        public override ICharacterMotor Motor => _motor ??= Create();

        float ICharacterControllerMotorSettings.GroundedPush => _groundedPush;

        ICharacterMotor Create()
        {
            if (TryGetComponent(out CharacterController characterController))
                return new CharacterControllerMotor(characterController, this);

            Debug.LogError("A CharacterController is needed on this GameObject - the character won't move.", this);
            return NullCharacterMotor.Instance;
        }
    }
}
