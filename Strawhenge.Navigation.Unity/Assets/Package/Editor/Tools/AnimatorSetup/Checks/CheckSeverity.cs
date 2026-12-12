namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // In order: a finding's severity sorts errors first.
    enum CheckSeverity
    {
        // It won't work at runtime: an animation never plays, or the character waits for a timeout.
        Error,

        // Probably wrong, or works worse than it could.
        Warning,

        // Worth a look; may be intended.
        Info
    }
}
