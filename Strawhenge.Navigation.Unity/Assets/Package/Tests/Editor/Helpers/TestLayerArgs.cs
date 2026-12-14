using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create;
using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // NavigationLayerArgs for the navigation layer tools' tests.
    static class TestLayerArgs
    {
        // A clip of its own for every field. clip makes one from a name (and tracks it for the tear-down).
        public static NavigationLayerArgs WithEveryClip(Func<string, AnimationClip> clip)
        {
            var args = new NavigationLayerArgs
            {
                Idle = clip("Idle"),
                Walk = clip("Walk"),
                Run = clip("Run"),
                Sprint = clip("Sprint"),
                Airborne = clip("Airborne"),
                Falling = clip("Falling"),
                StrafeIdle = clip("Strafe Idle")
            };

            foreach (var direction in StrafeDirections.All)
            {
                args.StrafeWalk.Set(direction, clip($"Strafe Walk {direction}"));
                args.StrafeRun.Set(direction, clip($"Strafe Run {direction}"));
            }

            return args;
        }
    }
}
