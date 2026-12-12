using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Landings
{
    // Created by the Add Landing tool (Assets > Create > Strawhenge > Navigation > Landing...), which also adds its
    // state to the Animator controller and gives it a free ID.
    public class LandingScriptableObject : ScriptableObject
    {
        internal const string IdFieldName = nameof(_id);

        [SerializeField] int _id;
        
        public int Id => _id;
    }
}