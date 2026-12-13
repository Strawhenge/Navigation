using Strawhenge.Navigation.Unity.Locomotion.Settings;
using System.Collections.Generic;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    // How MovementAnimationSyncScript reads its clips settings. Values are passed through, so inspector edits apply
    // at once. The pivot cycle offsets are kept by pivot ID, as they're looked up every frame a pivot plays; see
    // ProfileCacheVersion for when they're rebuilt.
    sealed class CachedAnimationClipsSettings : IAnimationClipsSettings
    {
        readonly IAnimationClipsSettings _settings;
        readonly ILogger _logger;
        readonly Dictionary<int, float> _pivotCycleOffsets = new();

        int _cachedVersion;

        // logger: warns about pivot entries that are ignored.
        internal CachedAnimationClipsSettings(IAnimationClipsSettings settings, ILogger logger)
        {
            _settings = settings;
            _logger = logger;
        }

        public float WalkSpeed => _settings.WalkSpeed;

        public float RunSpeed => _settings.RunSpeed;

        public float SprintSpeed => _settings.SprintSpeed;

        public float StrafeWalkSpeed => _settings.StrafeWalkSpeed;

        public float StrafeRunSpeed => _settings.StrafeRunSpeed;

        public float MinimumWalkPlaybackSpeed => _settings.MinimumWalkPlaybackSpeed;

        public float StrafeBackwardLegsAngle => _settings.StrafeBackwardLegsAngle;

        public float StrafeForwardLegsAngle => _settings.StrafeForwardLegsAngle;

        public float? StrafePhaseShift => _settings.StrafePhaseShift;

        // Read TryGetPivotCycleOffset instead: these are the entries as set, unfiltered.
        public IReadOnlyList<IPivotCycleOffset> PivotCycleOffsets => _settings.PivotCycleOffsets;

        internal bool TryGetPivotCycleOffset(int pivotId, out float cycleOffset)
        {
            RefreshPivotCycleOffsets();
            return _pivotCycleOffsets.TryGetValue(pivotId, out cycleOffset);
        }

        void RefreshPivotCycleOffsets()
        {
            if (_cachedVersion == ProfileCacheVersion.Current)
                return;

            _pivotCycleOffsets.Clear();

            var entries = _settings.PivotCycleOffsets;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];

                if (entry?.PivotId is not int pivotId)
                {
                    _logger.LogWarning($"Pivot cycle offset {i} has no pivot asset assigned - ignoring it.");
                    continue;
                }

                if (!_pivotCycleOffsets.TryAdd(pivotId, entry.CycleOffset))
                {
                    _logger.LogWarning(
                        $"Pivot cycle offset {i} is for pivot ID {pivotId}, which an earlier entry already has - " +
                        "ignoring it.");
                }
            }

            _cachedVersion = ProfileCacheVersion.Current;
        }
    }
}
