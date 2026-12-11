namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The parts NavigationAnimatorLayout looks for: missing, duplicated or misplaced.
    static class LayoutCheck
    {
        public static void Run(AnimatorCheckContext context)
        {
            foreach (var problem in context.Layout.Problems)
            {
                context.Add(SeverityOf(problem), CheckFindingKind.LayoutProblem, problem.Message, context.Controller);
            }
        }

        // Without Locomotion, Strafing, the pivot or the landing sub-state machine (or with a behaviour where its
        // events never come), pivots and landings are skipped by the start timeout and the cycles aren't kept in
        // step. Without the airborne state, jumps still work, but the jump tools have nowhere to add wind-ups.
        static CheckSeverity SeverityOf(AnimatorLayoutProblem problem) => problem.Kind switch
        {
            AnimatorLayoutProblemKind.Missing =>
                problem.Part is AnimatorLayoutPart.Airborne or AnimatorLayoutPart.Jumping
                    ? CheckSeverity.Warning
                    : CheckSeverity.Error,
            AnimatorLayoutProblemKind.NotOnSubStateMachine => CheckSeverity.Error,
            _ => CheckSeverity.Warning
        };
    }
}
