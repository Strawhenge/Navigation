#if UNITY_EDITOR
using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add;
using Strawhenge.Navigation.Unity.Tests.Helpers;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The PlayMode tests' controller is built by the setup tools' generators, so runtime tests run against the
    // shape consumers get.
    public class TestAnimatorControllerLayoutTests
    {
        [Test]
        public void Test_controller_has_every_part_the_setup_tools_build()
        {
            var controller = (AnimatorController)TestAnimatorController.CreateWithPivotAndLandingStates();

            var layout = NavigationAnimatorLayout.Find(controller);

            CollectionAssert.IsEmpty(layout.Problems);
            Assert.IsTrue(layout.Locomotion.HasSome());
            Assert.IsTrue(layout.Strafing.HasSome());
            Assert.IsTrue(layout.Pivot.HasSome());
            Assert.IsTrue(layout.Landing.HasSome());
            Assert.IsTrue(layout.Airborne.HasSome());
        }

        [Test]
        public void Test_controller_tags_are_the_setup_tools_tags()
        {
            Assert.AreEqual(GeneratedStateTags.Pivot, TestAnimatorController.PivotTag);
            Assert.AreEqual(GeneratedStateTags.Landing, TestAnimatorController.LandingTag);
        }
    }
}
#endif
