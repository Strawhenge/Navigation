namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    // Matching used when a jump starts; nothing allocates.
    static class JumpProfileExtensions
    {
        internal const string LeftFootPlantedTooltip =
            "Optional: the jump to play instead when the left foot is planted, such as a mirrored copy. The jump " +
            "above then plays when the right foot is planted; without one, it plays for either foot.";

        public static bool Matches(this IJumpProfile jump, float speed) => jump.SpeedRange.IsInRange(speed);

        // Why settings can't use the profile: false if they can.
        public static bool TryFindProblem(this IJumpProfile jump, out string problem)
        {
            if (jump.Id.HasValue)
            {
                problem = null;
                return false;
            }

            problem = "has no jump asset assigned";
            return true;
        }
    }
}
