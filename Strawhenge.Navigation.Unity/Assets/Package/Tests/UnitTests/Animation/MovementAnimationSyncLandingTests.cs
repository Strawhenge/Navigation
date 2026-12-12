using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.MovementSource;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The Animator plays a landing while Landing is set, through
    // TestAnimatorController.CreateWithPivotAndLandingStates: its landing state is entered while Landing is set and
    // exits as soon as it's cleared, as a consumer's should. A landing that's no longer wanted used to play its clip
    // to the end, as the Land trigger couldn't stop it.
    public class MovementAnimationSyncLandingTests
    {
        // Longer than the landing takes to play, and than MovementAnimationSyncScript's start timeout.
        const float WaitTimeout = 1f;

        readonly List<Object> _created = new();

        Animator _animator;
        FakeMovementSource _source;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var character = new GameObject("Character");
            character.SetActive(false);
            _created.Add(character);

            _animator = character.AddComponent<Animator>();
            _animator.runtimeAnimatorController = TestAnimatorController.CreateWithPivotAndLandingStates();
            _created.Add(_animator.runtimeAnimatorController);

            var sourceScript = character.AddComponent<FakeMovementSourceScript>();
            _source = sourceScript.Source;
            _source.IsActive = true;

            var manager = character.AddComponent<MovementSourceManagerScript>();
            manager.SetMovementSources(sourceScript);

            var sync = character.AddComponent<MovementAnimationSyncScript>();
            sync.SetClipsSettings(new FakeAnimationClipsSettings());
            sync.SetMovementSourceManager(manager);
            sync.SetLogger(new FakeLogger());

            character.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }

            _created.Clear();

            // Destroy is deferred to the end of the frame; wait so the next test starts clean.
            yield return null;
        }

        // Baseline for the tests below.
        [UnityTest]
        public IEnumerator Requested_landing_plays_until_it_ends()
        {
            _source.RequestLanding(TestAnimatorController.LandingId);
            yield return WaitUntil(IsPlayingLanding);
            Assert.IsTrue(IsPlayingLanding(), "The landing should play once requested.");

            yield return WaitUntil(() => _source.CompletedLandings > 0);

            Assert.AreEqual(1, _source.CompletedLandings, "The landing should complete once it ends.");
        }

        [UnityTest]
        public IEnumerator Cancelled_landing_stops_playing_straight_away()
        {
            _source.RequestLanding(TestAnimatorController.LandingId);
            yield return WaitUntil(IsPlayingLanding);
            Assume(IsPlayingLanding(), "the landing should be playing");

            _source.CancelLanding();
            yield return null;
            yield return null;

            Assert.IsFalse(IsPlayingLanding(), "A cancelled landing should stop rather than play its clip to the end.");
            Assert.AreEqual(0, _source.CompletedLandings, "A cancelled landing shouldn't complete.");
        }

        [UnityTest]
        public IEnumerator Landing_cancelled_before_it_starts_never_plays()
        {
            _source.RequestLanding(TestAnimatorController.LandingId);
            _source.CancelLanding();

            var played = false;

            for (var time = 0f; time < WaitTimeout; time += Time.deltaTime)
            {
                played |= IsPlayingLanding();
                yield return null;
            }

            Assert.IsFalse(played, "A landing cancelled before it started shouldn't play.");
            Assert.AreEqual(0, _source.CompletedLandings, "A cancelled landing shouldn't complete.");
        }

        static void Assume(bool condition, string failure) =>
            Assert.IsTrue(condition, $"Setup failed: {failure}.");

        bool IsPlayingLanding() => _animator.GetCurrentAnimatorStateInfo(0).IsTag(TestAnimatorController.LandingTag);

        static IEnumerator WaitUntil(Func<bool> condition)
        {
            for (var time = 0f; time < WaitTimeout && !condition(); time += Time.deltaTime)
                yield return null;
        }
    }
}
