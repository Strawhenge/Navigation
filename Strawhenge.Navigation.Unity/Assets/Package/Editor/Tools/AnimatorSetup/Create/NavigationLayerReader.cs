using FunctionalUtilities;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation.Gait;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // Reads a navigation layer back into the NavigationLayerArgs that would build it (NavigationLayerGenerator): the
    // gait trees' clips, the airborne and falling clips, and the Strafing options, worked out from the trees:
    // - legs turn round: Strafing is a 1D tree on 'Strafe Legs' holding a forward-legs and a backward-legs tree;
    // - mirror: every left-side child plays its right-side clip mirrored;
    // - uses Locomotion's clips: Strafing's idle, walk forward and run forward are Locomotion's idle, walk and run.
    // A gait tree whose children aren't all where the generator puts them can't be read, and is reported.
    static class NavigationLayerReader
    {
        const float Tolerance = 0.01f;

        static readonly float[] LocomotionGaits =
        {
            GaitMapping.Idle, GaitMapping.SlowestWalk, GaitMapping.Walk, GaitMapping.Run, GaitMapping.Sprint
        };

        public static NavigationLayerReading Read(NavigationAnimatorLayout layout)
        {
            var args = new NavigationLayerArgs { StrafeLegsTurnRound = true };
            var problems = new List<string>();
            var canReadLocomotion = true;
            var canReadStrafing = true;

            if (layout.Locomotion.HasSome(out var locomotion))
            {
                canReadLocomotion = ReadLocomotion(locomotion, args, problems);

                if (FindFalling(locomotion).HasSome(out var falling))
                    args.Falling = ClipOf(falling, problems);
            }

            if (layout.Airborne.HasSome(out var airborne))
                args.Airborne = ClipOf(airborne, problems);

            if (layout.Strafing.HasSome(out var strafing))
                canReadStrafing = ReadStrafing(strafing, args, problems);

            return new NavigationLayerReading(args, canReadLocomotion, canReadStrafing, problems);
        }

        // The state Locomotion goes to when 'Falling' is set.
        public static Maybe<AnimatorState> FindFalling(AnimatorState locomotion)
        {
            foreach (var transition in locomotion.transitions)
            {
                if (transition.destinationState == null)
                    continue;

                if (transition.conditions.Any(x =>
                        x.parameter == AnimatorParameters.Falling.Name && x.mode == AnimatorConditionMode.If))
                    return transition.destinationState;
            }

            return Maybe.None<AnimatorState>();
        }

        static AnimationClip ClipOf(AnimatorState state, List<string> problems)
        {
            switch (state.motion)
            {
                case null:
                    return null;
                case AnimationClip clip:
                    return clip;
                default:
                    problems.Add(
                        $"'{state.name}' plays '{state.motion.name}', which isn't a clip. It's left as it is " +
                        "unless you choose a clip for it.");
                    return null;
            }
        }

        static bool ReadLocomotion(AnimatorState state, NavigationLayerArgs args, List<string> problems)
        {
            if (state.motion == null)
                return true;

            if (state.motion is not BlendTree tree ||
                tree.blendType != BlendTreeType.Simple1D ||
                tree.blendParameter != AnimatorParameters.LocomotionGait.Name)
            {
                return CantRead(
                    problems, state, "Locomotion", $"isn't a 1D tree on '{AnimatorParameters.LocomotionGait.Name}'");
            }

            var clips = new Dictionary<float, AnimationClip>();

            foreach (var child in tree.children)
            {
                var gait = LocomotionGaits.FirstOrDefault(x => Mathf.Abs(x - child.threshold) <= Tolerance);

                if (child.motion is BlendTree || Mathf.Abs(gait - child.threshold) > Tolerance)
                    return CantRead(problems, state, "Locomotion", $"has '{NameOf(child)}' at {child.threshold}");

                if (!clips.TryAdd(gait, child.motion as AnimationClip))
                    return CantRead(problems, state, "Locomotion", $"has more than one child at {gait}");
            }

            clips.TryGetValue(GaitMapping.SlowestWalk, out var slowestWalk);
            clips.TryGetValue(GaitMapping.Walk, out var walk);

            if (slowestWalk != null && walk != null && slowestWalk != walk)
            {
                return CantRead(
                    problems, state, "Locomotion",
                    $"plays '{slowestWalk.name}' as its slowest walk and '{walk.name}' as its walk");
            }

            clips.TryGetValue(GaitMapping.Idle, out var idle);
            clips.TryGetValue(GaitMapping.Run, out var run);
            clips.TryGetValue(GaitMapping.Sprint, out var sprint);

            args.Idle = idle;
            args.Walk = walk != null ? walk : slowestWalk;
            args.Run = run;
            args.Sprint = sprint;

            return true;
        }

        static bool ReadStrafing(AnimatorState state, NavigationLayerArgs args, List<string> problems)
        {
            if (state.motion == null)
                return true;

            if (state.motion is not BlendTree tree)
                return CantRead(problems, state, "Strafing", "plays a clip, not a blend tree");

            var children = new Dictionary<(float radius, StrafeDirection direction), ChildMotion>();
            var idle = new List<Motion>();

            if (tree.blendType == BlendTreeType.Simple1D && tree.blendParameter == AnimatorParameters.StrafeLegs.Name)
            {
                if (!TryReadSplit(tree, children, idle, out var problem))
                    return CantRead(problems, state, "Strafing", problem);

                args.StrafeLegsTurnRound = true;
            }
            else
            {
                if (!TryReadDirectional(tree, StrafeLegsChildren.Single, children, idle, out var problem))
                    return CantRead(problems, state, "Strafing", problem);

                args.StrafeLegsTurnRound = false;
            }

            if (!TryReadMirroring(children, out var mirror, out var mirrorProblem))
                return CantRead(problems, state, "Strafing", mirrorProblem);

            foreach (var ((radius, direction), child) in children)
            {
                var ring = radius == GaitMapping.Walk ? args.StrafeWalk : args.StrafeRun;
                ring.Set(direction, child.motion as AnimationClip);
            }

            args.MirrorStrafeLeft = mirror;
            args.StrafeIdle = idle.FirstOrDefault() as AnimationClip;
            args.StrafeUsesLocomotionClips =
                args.Idle != null && args.Walk != null && args.Run != null &&
                args.StrafeIdle == args.Idle &&
                args.StrafeWalk.Get(StrafeDirection.Forward) == args.Walk &&
                args.StrafeRun.Get(StrafeDirection.Forward) == args.Run;

            return true;
        }

        static bool TryReadSplit(
            BlendTree tree,
            Dictionary<(float, StrafeDirection), ChildMotion> children,
            List<Motion> idle,
            out string problem)
        {
            var trees = tree.children;

            if (trees.Length != 2 ||
                !TryGetTreeAt(trees, NavigationLayerGenerator.ForwardLegsThreshold, out var forwardLegs) ||
                !TryGetTreeAt(trees, NavigationLayerGenerator.BackwardLegsThreshold, out var backwardLegs))
            {
                problem = $"isn't a tree at {NavigationLayerGenerator.ForwardLegsThreshold} (forward legs) and one " +
                          $"at {NavigationLayerGenerator.BackwardLegsThreshold} (backward legs)";
                return false;
            }

            return TryReadDirectional(forwardLegs, StrafeLegsChildren.ForwardLegs, children, idle, out problem) &&
                   TryReadDirectional(backwardLegs, StrafeLegsChildren.BackwardLegs, children, idle, out problem);
        }

        static bool TryGetTreeAt(ChildMotion[] children, float threshold, out BlendTree tree)
        {
            foreach (var child in children)
            {
                if (Mathf.Abs(child.threshold - threshold) > Tolerance || child.motion is not BlendTree found)
                    continue;

                tree = found;
                return true;
            }

            tree = null;
            return false;
        }

        // A directional tree laid out as the generator lays it out: idle at the centre, and on the walk and run rings
        // only the places the layout has. Each direction's own place gives its clip; places repeating another
        // direction's clip are skipped.
        static bool TryReadDirectional(
            BlendTree tree,
            (StrafeDirection position, StrafeDirection clipOf)[] layout,
            Dictionary<(float, StrafeDirection), ChildMotion> children,
            List<Motion> idle,
            out string problem)
        {
            if (tree.blendType != BlendTreeType.FreeformDirectional2D ||
                tree.blendParameter != AnimatorParameters.StrafeGaitX.Name ||
                tree.blendParameterY != AnimatorParameters.StrafeGaitY.Name)
            {
                problem = $"has '{tree.name}', which isn't a 2D Freeform Directional tree on the strafe gaits";
                return false;
            }

            var places = new HashSet<(float, StrafeDirection)>();
            var hasIdle = false;

            foreach (var child in tree.children)
            {
                if (child.motion is BlendTree)
                {
                    problem = $"has a nested tree '{child.motion.name}' in '{tree.name}'";
                    return false;
                }

                if (child.position.magnitude <= Tolerance)
                {
                    if (hasIdle)
                    {
                        problem = $"has more than one child at the centre of '{tree.name}'";
                        return false;
                    }

                    hasIdle = true;
                    idle.Add(child.motion);
                    continue;
                }

                if (!TryFindPlace(child.position, layout, out var place))
                {
                    problem = $"has '{NameOf(child)}' at {child.position} in '{tree.name}', where none goes";
                    return false;
                }

                if (!places.Add(place))
                {
                    problem = $"has more than one child at {child.position} in '{tree.name}'";
                    return false;
                }

                var (radius, direction) = place;
                if (layout.Any(x => x.position == direction && x.clipOf == direction))
                    children[(radius, direction)] = child;
            }

            problem = string.Empty;
            return true;
        }

        static bool TryFindPlace(
            Vector2 position,
            (StrafeDirection position, StrafeDirection clipOf)[] layout,
            out (float radius, StrafeDirection direction) place)
        {
            foreach (var radius in new[] { GaitMapping.Walk, GaitMapping.Run })
            {
                foreach (var (direction, _) in layout)
                {
                    if ((StrafeDirections.ToVector(direction) * radius - position).magnitude > Tolerance)
                        continue;

                    place = (radius, direction);
                    return true;
                }
            }

            place = default;
            return false;
        }

        // Mirroring is all or nothing: either every left-side child plays its right-side clip mirrored, or none is
        // mirrored.
        static bool TryReadMirroring(
            Dictionary<(float radius, StrafeDirection direction), ChildMotion> children,
            out bool mirror,
            out string problem)
        {
            mirror = false;
            problem = string.Empty;

            if (children.Any(x => x.Value.mirror && !StrafeDirections.IsLeft(x.Key.direction)))
            {
                problem = "has right-side children mirrored";
                return false;
            }

            var left = children.Where(x => StrafeDirections.IsLeft(x.Key.direction)).ToArray();
            var mirrored = left.Count(x => x.Value.mirror);

            if (mirrored == 0)
                return true;

            var allMirrorTheirRightSide = mirrored == left.Length && left.All(x =>
                children.TryGetValue((x.Key.radius, StrafeDirections.MirrorOf(x.Key.direction)), out var right) &&
                right.motion == x.Value.motion);

            if (!allMirrorTheirRightSide)
            {
                problem = "has only some left-side children playing their right-side clip mirrored";
                return false;
            }

            mirror = true;
            return true;
        }

        static bool CantRead(List<string> problems, AnimatorState state, string part, string problem)
        {
            problems.Add(
                $"'{state.name}' ({part}) {problem}, so its tree can't be read. It's left as it is unless you choose " +
                "to replace it.");
            return false;
        }

        static string NameOf(ChildMotion child) => child.motion != null ? child.motion.name : "(empty)";
    }
}
