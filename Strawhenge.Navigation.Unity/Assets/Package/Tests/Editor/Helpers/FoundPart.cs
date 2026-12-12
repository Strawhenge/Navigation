using FunctionalUtilities;
using NUnit.Framework;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // A NavigationAnimatorLayout part a test needs: the test fails if it's missing.
    static class FoundPart
    {
        public static T Of<T>(Maybe<T> part) =>
            part.HasSome(out var found) ? found : throw new AssertionException("The layout part is missing.");
    }
}
