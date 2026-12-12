using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Tests.Editor.Helpers
{
    // A reference-shaped controller the checker finds nothing wrong with (TestControllers.Checkable), and what was
    // made for it.
    sealed class CheckableController
    {
        public CheckableController(ReferenceShapedController parts, IReadOnlyList<Object> created)
        {
            Parts = parts;
            Created = created;
        }

        public ReferenceShapedController Parts { get; }

        public AnimatorController Controller => Parts.Controller;

        // The controller, its blend trees and clips: destroy them in the test's tear-down.
        public IReadOnlyList<Object> Created { get; }

        public BlendTree LocomotionTree => (BlendTree)Parts.Locomotion.motion;

        public BlendTree StrafingTree => (BlendTree)Parts.Strafing.motion;

        public void Destroy()
        {
            foreach (var created in Created)
            {
                if (created != null)
                    Object.DestroyImmediate(created);
            }
        }
    }
}
