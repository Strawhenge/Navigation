using Strawhenge.Common.Unity;
using System;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // IDs for pivots, jumps and landings. An ID belongs to its asset, not to a controller, so a new one must be free
    // in every asset of its type as well as in the controller. In place of Common's ParameterIdHelper, which only
    // reads the transitions from the layer's default state (and throws without one). TODO: Move the improvement to
    // Common.
    static class AnimatorIdHelper
    {
        // Every value a transition anywhere in the controller compares the ID parameter with.
        public static IEnumerable<int> UsedIds(AnimatorController controller, AnimatorParameter idParameter)
        {
            foreach (var transition in AnimatorControllerWalker.Transitions(controller))
            {
                foreach (var condition in transition.conditions)
                {
                    if (condition.parameter == idParameter.Name)
                        yield return Mathf.RoundToInt(condition.threshold);
                }
            }
        }

        // count consecutive IDs, all above every used ID (from 1 when none are used). A foot-variant pair takes 2.
        public static int[] NextIds(IEnumerable<int> usedIds, int count = 1)
        {
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), count, "At least one ID is needed.");

            var highest = 0;
            foreach (var id in usedIds)
                highest = Math.Max(highest, id);

            var ids = new int[count];
            for (var i = 0; i < count; i++)
                ids[i] = highest + 1 + i;

            return ids;
        }
    }
}
