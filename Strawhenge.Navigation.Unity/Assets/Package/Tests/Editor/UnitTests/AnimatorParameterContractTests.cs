using NUnit.Framework;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Animation;
using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Tests.Editor.Helpers;
using System;
using System.Linq;
using System.Reflection;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Tests.Editor
{
    // The contract lists every parameter MovementAnimationSyncScript sets, with the types and defaults it needs.
    // Adding them to a controller is Common's EnsureParameters, tested there.
    public class AnimatorParameterContractTests
    {
        AnimatorController _controller;

        [SetUp]
        public void SetUp() => _controller = TestControllers.Empty();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_controller);

        [Test]
        public void Contract_has_every_parameter_the_sync_script_sets()
        {
            var parameterNames = typeof(AnimatorParameters)
                .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(x => x.FieldType == typeof(AnimatorParameter))
                .Select(x => ((AnimatorParameter)x.GetValue(null)).Name)
                .ToArray();

            Assert.IsNotEmpty(parameterNames, "Setup failed: no parameters found.");
            CollectionAssert.AreEquivalent(
                parameterNames,
                AnimatorParameterContract.Parameters.Select(x => x.Name));
        }

        [Test]
        public void Ensure_adds_every_parameter_with_its_type()
        {
            AnimatorParameterContract.Ensure(_controller);

            foreach (var expected in AnimatorParameterContract.Parameters)
            {
                var parameter = Find(expected.Name);
                Assert.IsNotNull(parameter, $"'{expected.Name}' wasn't added.");
                Assert.AreEqual(expected.Type, parameter.type, expected.Name);
            }
        }

        [Test]
        public void Animation_speeds_default_to_1()
        {
            AnimatorParameterContract.Ensure(_controller);

            Assert.AreEqual(1f, Find(AnimatorParameters.MoveAnimationSpeed.Name).defaultFloat);
            Assert.AreEqual(1f, Find(AnimatorParameters.StrafeAnimationSpeed.Name).defaultFloat);
        }

        AnimatorControllerParameter Find(string name) =>
            Array.Find(_controller.parameters, x => x.name == name);
    }
}
