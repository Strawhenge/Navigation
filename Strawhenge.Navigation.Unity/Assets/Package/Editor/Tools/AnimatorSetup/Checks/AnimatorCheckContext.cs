using FunctionalUtilities;
using Strawhenge.Common.Unity.Editor.Helpers;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // What every check reads, worked out once, and the findings they add.
    sealed class AnimatorCheckContext
    {
        readonly List<CheckFinding> _findings = new();

        public AnimatorCheckContext(AnimatorCheckArgs args)
        {
            Args = args;
            Resolved = args.Controller;
            Controller = args.Controller.Controller;
            Layout = NavigationAnimatorLayout.Find(Controller);
            Transitions = AnimatorControllerWalker.WalkTransitions(Controller).ToArray();

            var layers = Controller.layers;
            LayerRoot = Layout.LayerIndex < layers.Length && layers[Layout.LayerIndex].stateMachine != null
                ? layers[Layout.LayerIndex].stateMachine
                : Maybe.None<AnimatorStateMachine>();
        }

        public AnimatorCheckArgs Args { get; }

        public ResolvedAnimatorController Resolved { get; }

        public AnimatorController Controller { get; }

        public NavigationAnimatorLayout Layout { get; }

        // The root state machine of the layer the package's parts are on; None if the controller has no layers.
        public Maybe<AnimatorStateMachine> LayerRoot { get; }

        public IReadOnlyList<WalkedTransition> Transitions { get; }

        public IReadOnlyList<CheckFinding> Findings => _findings;

        public void Error(CheckFindingKind kind, string message, Object context) =>
            _findings.Add(new CheckFinding(CheckSeverity.Error, kind, message, context));

        public void Warning(CheckFindingKind kind, string message, Object context) =>
            _findings.Add(new CheckFinding(CheckSeverity.Warning, kind, message, context));

        public void Info(CheckFindingKind kind, string message, Object context) =>
            _findings.Add(new CheckFinding(CheckSeverity.Info, kind, message, context));

        public void Add(CheckSeverity severity, CheckFindingKind kind, string message, Object context) =>
            _findings.Add(new CheckFinding(severity, kind, message, context));
    }
}
