using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Tests.Fakes;

namespace Strawhenge.Navigation.Unity.Tests
{
    // MovementAnimationSyncScript reads its clips settings through CachedAnimationClipsSettings, which keeps the pivot
    // cycle offsets by pivot ID.
    public class AnimationClipsSettingsCacheTests
    {
        FakeAnimationClipsSettings _settings;
        FakeLogger _logger;
        CachedAnimationClipsSettings _cache;

        [SetUp]
        public void SetUp()
        {
            _settings = new FakeAnimationClipsSettings();
            _logger = new FakeLogger();
            _cache = new CachedAnimationClipsSettings(_settings, _logger);

            // A new cache reads its entries on first use; make sure an earlier test's cache version can't hide them.
            ProfileCacheVersion.Invalidate();
        }

        [Test]
        public void Pivot_cycle_offset_is_found_by_pivot_id()
        {
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.25f));
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(7, 0.75f));

            Assert.IsTrue(_cache.TryGetPivotCycleOffset(7, out var cycleOffset));
            Assert.AreEqual(0.75f, cycleOffset);
        }

        [Test]
        public void Pivot_without_an_entry_has_no_cycle_offset()
        {
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.25f));

            Assert.IsFalse(_cache.TryGetPivotCycleOffset(4, out _));
        }

        [Test]
        public void Entry_without_a_pivot_asset_is_ignored_with_a_warning()
        {
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(null, 0.25f));
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.5f));

            Assert.IsTrue(_cache.TryGetPivotCycleOffset(3, out var cycleOffset), "The other entry should still be used.");
            Assert.AreEqual(0.5f, cycleOffset);
            Assert.AreEqual(1, _logger.Warnings.Count);
        }

        [Test]
        public void First_of_two_entries_for_the_same_pivot_wins_with_a_warning()
        {
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.25f));
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.75f));

            Assert.IsTrue(_cache.TryGetPivotCycleOffset(3, out var cycleOffset));
            Assert.AreEqual(0.25f, cycleOffset);
            Assert.AreEqual(1, _logger.Warnings.Count);
        }

        [Test]
        public void Entries_are_warned_about_once()
        {
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(null, 0.25f));

            _cache.TryGetPivotCycleOffset(3, out _);
            _cache.TryGetPivotCycleOffset(3, out _);

            Assert.AreEqual(1, _logger.Warnings.Count);
        }

        // In the Editor, an edit to the settings invalidates the cache, and the entries are read again.
        [Test]
        public void Entries_are_read_again_once_invalidated()
        {
            Assume(!_cache.TryGetPivotCycleOffset(3, out _), "there should be no entry yet");
            _settings.PivotCycleOffsetList.Add(new FakePivotCycleOffset(3, 0.25f));

            ProfileCacheVersion.Invalidate();

            Assert.IsTrue(_cache.TryGetPivotCycleOffset(3, out _));
        }

        [Test]
        public void Values_are_passed_through()
        {
            _settings.WalkSpeed = 1.2f;
            _settings.StrafePhaseShift = -0.3f;

            Assert.AreEqual(1.2f, _cache.WalkSpeed);
            Assert.AreEqual(-0.3f, _cache.StrafePhaseShift);
        }

        static void Assume(bool condition, string failure) =>
            Assert.IsTrue(condition, $"Setup failed: {failure}.");
    }
}
