using UnityEngine;

namespace Strawhenge.Navigation.Unity
{
    // Which clips settings go with an Animator controller, usually an AnimatorOverrideController. Asked by
    // MovementAnimationSyncScript in its Start and when its Animator is given another controller, not every frame.
    public interface IAnimationClipsSettingsResolver // TODO Decide if this interface is actually needed.
    {
        // False when it has none for the controller.
        bool TryGetSettings(RuntimeAnimatorController controller, out IAnimationClipsSettings settings);
    }
}
