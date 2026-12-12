using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver
{
    // Test hooks. Call them before Awake (while the GameObject is inactive).
    public partial class AnimationClipsSettingsResolverScript
    {
        ILogger _loggerOverride;

        internal void SetEntries(params AnimationClipsSettingsResolverEntry[] entries) => _entries = entries;

        internal void SetLogger(ILogger logger) => _loggerOverride = logger;
    }
}
