using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    // Created by the Add Jump tool (Assets > Create > Strawhenge > Navigation > Jump...), which also adds its
    // wind-up states to the Animator controller and gives it a free ID.
    public class JumpScriptableObject : ScriptableObject
    {
        internal const string IdFieldName = nameof(_id);

        [SerializeField] int _id;

        public int Id => _id;
    }
}
