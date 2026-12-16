using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.UpperBodyStabilizer
{
    // Tells a pelvis' swing (the rocking and twisting of each stride) from the way it's held (the lean of a run, say),
    // by keeping a running average of its rotation relative to the character. Nothing allocates.
    sealed class PelvisSwingFilter
    {
        Quaternion? _average;

        // pelvis: its rotation relative to the character, so turning the character isn't swing. smoothingTime: about
        // how long (seconds) the average looks back; it should cover most of a stride. Returns the rotation, also
        // relative to the character, that takes the pelvis from where it is to its average.
        internal Quaternion Update(Quaternion pelvis, float smoothingTime, float deltaTime)
        {
            var blend = smoothingTime > 0f ? 1f - Mathf.Exp(-deltaTime / smoothingTime) : 1f;
            var average = Quaternion.Slerp(_average ?? pelvis, pelvis, blend);

            _average = average;
            return average * Quaternion.Inverse(pelvis);
        }

        // Starts again from the next pelvis rotation given.
        internal void Reset() => _average = null;
    }
}
