#if UNITY_EDITOR
using NUnit.Framework;
using Strawhenge.Navigation.Unity.Editor;
using UnityEditor.Animations;

namespace Strawhenge.Navigation.Unity.Tests
{
    // The PlayMode tests can use the setup tools' Editor code: the test controller's pivot and landing are found
    // as the tools would find them in a consumer's controller.
    public class TestAnimatorControllerLayoutTests
    {
        [Test]
        public void Test_controller_pivot_and_landing_are_found_by_the_setup_tools()
        {
            var controller = (AnimatorController)TestAnimatorController.CreateWithPivotAndLandingStates();

            var layout = NavigationAnimatorLayout.Find(controller);

            Assert.IsNotNull(layout.Pivot);
            Assert.IsNotNull(layout.Landing);
        }
    }
}
#endif
