using NUnit.Framework;
using Strawhenge.Common.Unity;
using System;
using System.Linq;
using System.Reflection;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Strawhenge.Navigation.Unity.Editor.Tests
{
    // The setup tools give a controller the parameters MovementAnimationSyncScript sets, without changing ones it has.
    public class AnimatorParameterSetupTests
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
        public void Adds_every_parameter_to_an_empty_controller_with_its_type()
        {
            var result = AnimatorParameterSetup.EnsureParameters(_controller);

            foreach (var expected in AnimatorParameterContract.Parameters)
            {
                var parameter = Find(expected.Name);
                Assert.IsNotNull(parameter, $"'{expected.Name}' wasn't added.");
                Assert.AreEqual(expected.Type, parameter.type, expected.Name);
            }

            CollectionAssert.AreEquivalent(AnimatorParameterContract.Parameters.Select(x => x.Name), result.Added);
            CollectionAssert.IsEmpty(result.TypeMismatches);
        }

        [Test]
        public void Animation_speeds_default_to_1()
        {
            AnimatorParameterSetup.EnsureParameters(_controller);

            Assert.AreEqual(1f, Find(AnimatorParameters.MoveAnimationSpeed.Name).defaultFloat);
            Assert.AreEqual(1f, Find(AnimatorParameters.StrafeAnimationSpeed.Name).defaultFloat);
        }

        [Test]
        public void Leaves_a_parameter_the_controller_already_has()
        {
            _controller.AddParameter(new AnimatorControllerParameter
            {
                name = AnimatorParameters.MoveSpeed.Name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 5f
            });

            var result = AnimatorParameterSetup.EnsureParameters(_controller);

            Assert.AreEqual(1, _controller.parameters.Count(x => x.name == AnimatorParameters.MoveSpeed.Name));
            Assert.AreEqual(5f, Find(AnimatorParameters.MoveSpeed.Name).defaultFloat);
            CollectionAssert.DoesNotContain(result.Added, AnimatorParameters.MoveSpeed.Name);
        }

        [Test]
        public void Reports_a_parameter_with_another_type_without_changing_it()
        {
            _controller.AddParameter(AnimatorParameters.Pivoting.Name, AnimatorControllerParameterType.Trigger);

            var result = AnimatorParameterSetup.EnsureParameters(_controller);

            var mismatch = result.TypeMismatches.Single();
            Assert.AreEqual(AnimatorParameters.Pivoting.Name, mismatch.Name);
            Assert.AreEqual(AnimatorControllerParameterType.Bool, mismatch.ExpectedType);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, mismatch.ActualType);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, Find(AnimatorParameters.Pivoting.Name).type);
        }

        AnimatorControllerParameter Find(string name) =>
            Array.Find(_controller.parameters, x => x.name == name);
    }
}
