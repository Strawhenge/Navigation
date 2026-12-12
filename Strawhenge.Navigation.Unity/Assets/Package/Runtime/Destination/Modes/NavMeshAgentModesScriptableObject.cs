using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination.Modes
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/NavMeshAgent Modes")]
    public class NavMeshAgentModesScriptableObject : ScriptableObject, INavMeshAgentModes
    {
        [SerializeField] SerializedNavMeshAgentMode _default = new();
        [SerializeField] SerializedNavMeshAgentMode _leisurely = new();

        INavMeshAgentMode INavMeshAgentModes.Default => _default;

        INavMeshAgentMode INavMeshAgentModes.Leisurely => _leisurely;
    }
}