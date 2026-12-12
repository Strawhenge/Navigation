namespace Strawhenge.Navigation.Unity.Maneuvers.Pivots
{
    // Matching used every frame by LocomotionScript: plain loops over the ranges, so nothing allocates.
    static class PivotProfileExtensions
    {
        internal const string LeftFootPlantedTooltip =
            "Optional: the pivot to play instead when the left foot is planted, such as a mirrored copy. The pivot " +
            "above then plays when the right foot is planted; without one, it plays for either foot.";

        public static bool Matches(this IPivotProfile pivot, float speed, float turnAngle) =>
            pivot.SpeedRange.IsInRange(speed) && pivot.IsInAngleRange(turnAngle);

        public static bool IsInAngleRange(this IPivotProfile pivot, float turnAngle)
        {
            var angleRanges = pivot.AngleRanges;

            for (var i = 0; i < angleRanges.Count; i++)
            {
                if (angleRanges[i].IsInRange(turnAngle))
                    return true;
            }

            return false;
        }

        // Why settings can't use the profile: false if they can.
        public static bool TryFindProblem(this IPivotProfile pivot, out string problem)
        {
            if (pivot.Id.HasValue)
            {
                problem = null;
                return false;
            }

            problem = "has no pivot asset assigned";
            return true;
        }
    }
}
