namespace Strawhenge.Navigation.Unity.Destination
{
    interface INavMeshAgentModes
    {
        INavMeshAgentMode Default { get; }

        INavMeshAgentMode Leisurely { get; }
    }
}
