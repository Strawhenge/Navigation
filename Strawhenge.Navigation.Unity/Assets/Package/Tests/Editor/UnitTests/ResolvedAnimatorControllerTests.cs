using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // Characters share a base controller with an override per set of clips: the tools edit the base controller and
    // read the clips through the override.
    public class ResolvedAnimatorControllerTests
    {
        AnimatorController _controller;
        AnimationClip _clip;
        AnimationClip _otherClip;
        AnimationClip _replacement;
        AnimatorOverrideController _overrides;

        [SetUp]
        public void SetUp()
        {
            _controller = TestControllers.Empty();
            _clip = new AnimationClip { name = "Walk" };
            _otherClip = new AnimationClip { name = "Run" };
            _replacement = new AnimationClip { name = "Other Walk" };

            var root = _controller.layers[0].stateMachine;
            root.AddState("Walk").motion = _clip;
            root.AddState("Run").motion = _otherClip;
        }

        [TearDown]
        public void TearDown()
        {
            if (_overrides != null)
                Object.DestroyImmediate(_overrides);

            Object.DestroyImmediate(_controller);
            Object.DestroyImmediate(_clip);
            Object.DestroyImmediate(_otherClip);
            Object.DestroyImmediate(_replacement);
        }

        [Test]
        public void A_controller_resolves_to_itself_with_its_own_clips()
        {
            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_controller, out var resolved));

            Assert.AreSame(_controller, resolved.Controller);
            Assert.IsFalse(resolved.IsOverride);
            Assert.AreSame(_clip, resolved.ResolveClip(_clip));
        }

        [Test]
        public void An_override_resolves_to_its_controller_with_the_clips_it_puts_in_place()
        {
            _overrides = new AnimatorOverrideController(_controller);
            _overrides[_clip] = _replacement;

            Assert.IsTrue(ResolvedAnimatorController.TryResolve(_overrides, out var resolved));

            Assert.AreSame(_controller, resolved.Controller);
            Assert.IsTrue(resolved.IsOverride);
            Assert.AreSame(_replacement, resolved.ResolveClip(_clip));
        }

        [Test]
        public void An_override_keeps_the_clips_it_does_not_replace()
        {
            _overrides = new AnimatorOverrideController(_controller);
            _overrides[_clip] = _replacement;

            ResolvedAnimatorController.TryResolve(_overrides, out var resolved);

            Assert.AreSame(_otherClip, resolved.ResolveClip(_otherClip));
        }

        [Test]
        public void An_override_without_a_controller_does_not_resolve()
        {
            _overrides = new AnimatorOverrideController();

            Assert.IsFalse(ResolvedAnimatorController.TryResolve(_overrides, out _));
        }

        [Test]
        public void Nothing_does_not_resolve()
        {
            Assert.IsFalse(ResolvedAnimatorController.TryResolve(null, out _));
        }
    }
}
