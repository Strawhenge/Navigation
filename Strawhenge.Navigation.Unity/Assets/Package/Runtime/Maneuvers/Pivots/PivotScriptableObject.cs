using UnityEngine;

namespace Strawhenge.Navigation.Unity.Maneuvers.Pivots
{
    // Created by the Add Pivot tool (Assets > Create > Strawhenge > Navigation > Pivot...), which also adds its
    // states to the Animator controller and gives it a free ID.
    public class PivotScriptableObject : ScriptableObject
    {
        internal const string IdFieldName = nameof(_id);

        [SerializeField] int _id;

        public int Id => _id;
    }
}