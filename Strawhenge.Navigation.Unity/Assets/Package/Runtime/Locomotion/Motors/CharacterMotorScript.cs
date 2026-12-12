using UnityEngine;

namespace Strawhenge.Navigation.Unity.Locomotion.Motors
{
    public abstract class CharacterMotorScript : MonoBehaviour
    {
        public abstract ICharacterMotor Motor { get; }
    }
}
