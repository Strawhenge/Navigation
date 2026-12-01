using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    // TODO: Remove this from asset menu and generate via editor tool.
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Jump")]
    public class JumpScriptableObject : ScriptableObject
    {
        internal const string IdFieldName = nameof(_id);

        [SerializeField] int _id;

        public int Id => _id;
    }
}
