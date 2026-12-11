namespace Strawhenge.Navigation.Unity.Maneuvers.Jumps
{
    // Matching used when a jump starts: plain loops over the ranges, so nothing allocates.
    static class StrafeJumpProfileExtensions
    {
        internal const string DirectionRangesTooltip =
            "Signed angles in degrees from the character's facing to the direction of the jump: " +
            "0 forward, 90 right, -90 left, 180 / -180 back. Standing still counts as 0, so a standing jump " +
            "needs -180 to 180. Empty never matches.";

        public static bool Matches(this IStrafeJumpProfile jump, float speed, float direction) =>
            jump.SpeedRange.IsInRange(speed) && jump.IsInDirectionRange(direction);

        public static bool IsInDirectionRange(this IStrafeJumpProfile jump, float direction)
        {
            var directionRanges = jump.DirectionRanges;

            for (var i = 0; i < directionRanges.Count; i++)
            {
                if (directionRanges[i].IsInRange(direction))
                    return true;
            }

            return false;
        }

        // Why settings can't use the profile: false if they can.
        public static bool TryFindProblem(this IStrafeJumpProfile jump, out string problem)
        {
            if (!jump.Id.HasValue)
            {
                problem = "has no jump asset assigned";
                return true;
            }

            if (jump.DirectionRanges.Count == 0)
            {
                problem = "has no direction ranges, so it can never match";
                return true;
            }

            problem = null;
            return false;
        }
    }
}
