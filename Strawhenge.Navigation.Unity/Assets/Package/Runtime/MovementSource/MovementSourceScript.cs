using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource
{
    public abstract class MovementSourceScript : MonoBehaviour
    {
        public abstract IMovementSource MovementSource { get; }
    }
}