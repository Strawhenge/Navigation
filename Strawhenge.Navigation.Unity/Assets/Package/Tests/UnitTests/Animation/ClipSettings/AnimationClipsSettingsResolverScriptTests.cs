using NUnit.Framework;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver;
using Strawhenge.Navigation.Unity.Tests.Fakes;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The scene's AnimationClipsSettingsResolverScript: one in use at a time, its entries and registrations looked up
    // by controller.
    public class AnimationClipsSettingsResolverScriptTests
    {
        readonly List<Object> _created = new();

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

        [Test]
        public void Enabled_it_is_the_one_in_use()
        {
            var resolver = CreateResolver(new FakeLogger());

            Assert.IsTrue(AnimationClipsSettingsResolverScript.Current.HasSome(out var current));
            Assert.AreSame(resolver, current);
        }

        [Test]
        public void Disabled_it_is_no_longer_in_use()
        {
            var resolver = CreateResolver(new FakeLogger());
            Assert.IsTrue(
                AnimationClipsSettingsResolverScript.Current.HasSome(out var current) && current == resolver,
                "Setup failed: not in use.");

            resolver.enabled = false;

            Assert.IsFalse(AnimationClipsSettingsResolverScript.Current.HasSome());
        }

        [Test]
        public void A_second_is_ignored_with_a_warning()
        {
            var first = CreateResolver(new FakeLogger());
            var logger = new FakeLogger();

            CreateResolver(logger);

            Assert.IsTrue(AnimationClipsSettingsResolverScript.Current.HasSome(out var current));
            Assert.AreSame(first, current);
            Assert.AreEqual(1, logger.Warnings.Count);
        }

        [Test]
        public void Finds_an_entrys_settings_by_its_controller()
        {
            var controller = CreateController();
            var other = CreateController();
            var settings = CreateSettings();
            var otherSettings = CreateSettings();

            var resolver = CreateResolver(
                new FakeLogger(),
                new AnimationClipsSettingsResolverEntry(controller, settings),
                new AnimationClipsSettingsResolverEntry(other, otherSettings));

            Assert.IsTrue(resolver.TryGetSettings(controller, out var found));
            Assert.AreSame(settings, found);
            Assert.IsTrue(resolver.HasEntryFor(controller));
        }

        [Test]
        public void Has_no_settings_for_a_controller_without_an_entry()
        {
            var resolver = CreateResolver(
                new FakeLogger(),
                new AnimationClipsSettingsResolverEntry(CreateController(), CreateSettings()));

            Assert.IsFalse(resolver.TryGetSettings(CreateController(), out _));
            Assert.IsFalse(resolver.TryGetSettings(null, out _));
        }

        [Test]
        public void Entries_missing_their_controller_or_settings_are_ignored_with_a_warning()
        {
            var controller = CreateController();
            var logger = new FakeLogger();

            var resolver = CreateResolver(
                logger,
                new AnimationClipsSettingsResolverEntry(null, CreateSettings()),
                new AnimationClipsSettingsResolverEntry(controller, null));

            Assert.IsFalse(resolver.TryGetSettings(controller, out _));
            Assert.IsFalse(resolver.HasEntryFor(controller));
            Assert.AreEqual(2, logger.Warnings.Count);
        }

        [Test]
        public void A_controllers_first_entry_wins_with_a_warning_for_the_others()
        {
            var controller = CreateController();
            var first = CreateSettings();
            var logger = new FakeLogger();

            var resolver = CreateResolver(
                logger,
                new AnimationClipsSettingsResolverEntry(controller, first),
                new AnimationClipsSettingsResolverEntry(controller, CreateSettings()));

            resolver.TryGetSettings(controller, out var found);
            Assert.AreSame(first, found);
            Assert.AreEqual(1, logger.Warnings.Count);
        }

        [Test]
        public void Registered_settings_are_found_until_unregistered()
        {
            var resolver = CreateResolver(new FakeLogger());
            var controller = CreateController();
            var settings = new FakeAnimationClipsSettings();

            resolver.Register(controller, settings);
            Assert.IsTrue(resolver.TryGetSettings(controller, out var found));
            Assert.AreSame(settings, found);

            resolver.Unregister(controller);
            Assert.IsFalse(resolver.TryGetSettings(controller, out _));
        }

        [Test]
        public void Registering_replaces_an_entrys_settings()
        {
            var controller = CreateController();
            var resolver = CreateResolver(
                new FakeLogger(),
                new AnimationClipsSettingsResolverEntry(controller, CreateSettings()));
            var settings = new FakeAnimationClipsSettings();

            resolver.Register(controller, settings);

            resolver.TryGetSettings(controller, out var found);
            Assert.AreSame(settings, found);
        }

        AnimationClipsSettingsResolverScript CreateResolver(
            FakeLogger logger,
            params AnimationClipsSettingsResolverEntry[] entries)
        {
            var resolverObject = new GameObject("Resolver");
            resolverObject.SetActive(false);
            _created.Add(resolverObject);

            var resolver = resolverObject.AddComponent<AnimationClipsSettingsResolverScript>();
            resolver.SetLogger(logger);
            resolver.SetEntries(entries);

            resolverObject.SetActive(true);
            return resolver;
        }

        RuntimeAnimatorController CreateController()
        {
            var controller = TestAnimatorController.Create();
            _created.Add(controller);
            return controller;
        }

        AnimationClipsSettingsScriptableObject CreateSettings()
        {
            var settings = ScriptableObject.CreateInstance<AnimationClipsSettingsScriptableObject>();
            _created.Add(settings);
            return settings;
        }
    }
}
