using System.Collections.Generic;
using System.Linq;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // Checks an Animator controller (or override controller) against what MovementAnimationSyncScript and the
    // package's StateMachineBehaviours need, and optionally against the ID assets and the characters' settings.
    // Report only: it changes nothing. Behaviours aren't checked at runtime, so this is the only place they are.
    static class AnimatorControllerChecker
    {
        // Errors first, then warnings, then hints; in the order found within each.
        public static IReadOnlyList<CheckFinding> Check(AnimatorCheckArgs args)
        {
            var context = new AnimatorCheckContext(args);

            LayoutCheck.Run(context);
            ParameterCheck.Run(context);
            TransitionCheck.Run(context);
            PivotAndLandingCheck.Run(context);
            GaitTreeCheck.Run(context);
            MotionCheck.Run(context);
            ExitCheck.Run(context);
            IdCheck.Run(context);
            ProfileCheck.Run(context);

            return context.Findings
                .OrderBy(x => x.Severity)
                .ToArray();
        }
    }
}
