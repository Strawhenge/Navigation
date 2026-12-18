using Strawhenge.Navigation.Unity.Destination.Settings;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination
{
    // Where to calculate a request's path to. An exact request goes to its location as given. An
    // approximate request goes to the nearest point on the NavMesh within ApproximateSearchDistance,
    // which is its own location when that's on the NavMesh. The path there may still be partial, ending
    // at the closest point the character can reach, which approximate requests accept unless they require a
    // complete path.
    class TargetResolver
    {
        readonly Agent _agent;
        readonly IDestinationSettings _settings;

        public TargetResolver(Agent agent, IDestinationSettings settings)
        {
            _agent = agent;
            _settings = settings;
        }

        // Where the request's target was when it was last resolved, so when the agent's path was last calculated. A
        // moving target has usually moved on since.
        public Vector3 ResolvedLocation { get; private set; }

        // When this is false, failure is what to end the trip with.
        public bool TryResolve(DestinationArgs.DestinationArgs args, out Vector3 target, out DestinationResult failure)
        {
            failure = DestinationResult.Inaccessible;

            if (!args.Target.TryGetLocation(out var location))
            {
                target = default;
                failure = DestinationResult.TargetLost;
                return false;
            }

            if (args.LocationMustBeExact)
            {
                target = location;
            }
            else if (!_agent.TryGetNearestNavMeshPoint(
                         location,
                         args.Leisurely,
                         _settings.ApproximateSearchDistance,
                         out target))
            {
                return false;
            }

            ResolvedLocation = location;
            return true;
        }
    }
}
