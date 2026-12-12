namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // What the checker found, so tests and tools can tell findings apart without reading their messages.
    enum CheckFindingKind
    {
        LayoutProblem,
        MissingParameter,
        WrongParameterType,
        LeftoverParameter,
        UnknownConditionParameter,
        OrphanedTransition,
        NormalizedDuration,
        MixedWriteDefaults,
        MissingStopTransition,
        PivotFromAnyState,
        LandingCanTransitionToSelf,
        SameIdTwice,
        GaitTreeMissing,
        GaitTreeType,
        GaitTreeParameter,
        GaitTreeThreshold,
        GaitTreeTimeScale,
        StateParameter,
        MissingMotion,
        MissingJumpLaunchEvent,
        ExitIgnoresStrafing,
        IdWithoutAsset,
        DuplicateAssetId,
        IdTooLarge,
        ProfileIdWithoutTransition,
        InconsistentPairing,
        PairedWithItself,
        UnpairedFootVariants
    }
}
