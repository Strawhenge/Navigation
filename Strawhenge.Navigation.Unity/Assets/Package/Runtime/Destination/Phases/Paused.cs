namespace Strawhenge.Navigation.Unity.Destination
{
    // A pause is held (DestinationController.Pause). Disables the agent as soon as it's entered, so it stops
    // moving the character and frees its avoidance priority slot straight away. Waits: releasing the last pause
    // starts the request again from where the character is, through Preparing.
    class Paused : Phase
    {
        readonly Agent _agent;

        public Paused(Agent agent)
        {
            _agent = agent;
        }

        public override void Enter(DestinationArgs args, bool strafe)
        {
            _agent.Disable();
        }

        public override PhaseStep Update(DestinationArgs args, float deltaTime) => PhaseStep.Continue;
    }
}