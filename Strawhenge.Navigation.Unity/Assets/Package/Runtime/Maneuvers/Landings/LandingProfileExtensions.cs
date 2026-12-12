namespace Strawhenge.Navigation.Unity.Maneuvers.Landings
{
    // Matching used by LocomotionScript when landing; nothing allocates.
    static class LandingProfileExtensions
    {
        public static bool Matches(this ILandingProfile landing, float speed, float fallDistance) =>
            landing.SpeedRange.IsInRange(speed) && landing.FallDistanceRange.IsInRange(fallDistance);

        // Why settings can't use the profile: false if they can.
        public static bool TryFindProblem(this ILandingProfile landing, out string problem)
        {
            if (landing.Id.HasValue)
            {
                problem = null;
                return false;
            }

            problem = "has no landing asset assigned";
            return true;
        }
    }
}
