namespace Strawhenge.Navigation.Unity.Destination.Modes
{
    interface INavMeshAgentModes
    {
        INavMeshAgentMode Default { get; }

        INavMeshAgentMode Leisurely { get; }
    }
}
