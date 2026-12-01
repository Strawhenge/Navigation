#if UNITY_EDITOR
using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor;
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
            Assert.IsNotNull(layout.Locomotion);
            Assert.IsNotNull(layout.Strafing);
            Assert.IsNotNull(layout.Pivot);
            Assert.IsNotNull(layout.Landing);
            Assert.IsNotNull(layout.Airborne);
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
