using Strawhenge.Common.Unity.Serialization;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination.Settings
{
    [CreateAssetMenu(menuName = "Strawhenge/Navigation/Destination Settings")]
    public class DestinationSettingsScriptableObject : ScriptableObject, IDestinationSettings
    {
        [Header("Jumping")]
        [Tooltip("Horizontal speed while jumping across an off-mesh link.")]
        [SerializeField] float _jumpSpeed = DefaultDestinationSettings.JumpSpeed;

        [Header("Falling")]
        [Tooltip("Horizontal speed while dropping down an off-mesh link.")]
        [SerializeField] float _fallHorizontalSpeed = DefaultDestinationSettings.FallHorizontalSpeed;

        [Tooltip("Downward acceleration while dropping down an off-mesh link.")]
        [SerializeField] float _fallAcceleration = DefaultDestinationSettings.FallAcceleration;

        [Tooltip("Layers that count as ground when checking whether a drop has left its ledge. " +
                 "Leave out layers of the character's own colliders (hitboxes, ragdoll parts).")]
        [SerializeField] LayerMask _groundLayers = DefaultDestinationSettings.GroundLayers;

        [Header("Approximate Destinations")]
        [Tooltip("How far from an approximate destination to look for the nearest point on the NavMesh, " +
                 "when the destination itself isn't on it. Exact destinations are never moved.")]
        [SerializeField] float _approximateSearchDistance = DefaultDestinationSettings.ApproximateSearchDistance;

        [Header("Pivots")]
        [Tooltip("Pivots played instead of turning on the spot, before a trip sets off.")]
        [SerializeField] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _stationaryPivots;

        [Tooltip("Pivots played instead of turning while following a path.")]
        [SerializeField] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _movingPivots;

        [Header("Jumps")]
        [Tooltip("Jumps played across an off-mesh link while not strafing. The first that matches waits at the " +
                 "start of the link for its wind-up animation to launch the jump; with no match, the jump " +
                 "launches straight away.")]
        [SerializeField] SerializedSource<
            IJumpProfile,
            SerializedJumpProfile,
            JumpProfileScriptableObject>[] _jumps;

        [Tooltip("Jumps played across an off-mesh link while strafing, matched on speed and the link's direction. " +
                 "With no match, the jump launches straight away.")]
        [SerializeField] SerializedSource<
            IStrafeJumpProfile,
            SerializedStrafeJumpProfile,
            StrafeJumpProfileScriptableObject>[] _strafeJumps;

        [Header("Landings")]
        [Tooltip("Landings played after jumping across an off-mesh link.")]
        [SerializeField] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _jumpLandings;

        [Tooltip("Landings played after dropping down an off-mesh link.")]
        [SerializeField] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _fallLandings;

        [Header("Animation")]
        [Tooltip("Longest wait for a pivot or landing to be completed, or a jump's wind-up to launch it, " +
                 "before carrying on without it. Must be longer than the longest pivot or landing animation.")]
        [SerializeField] float _animatorWaitTimeout = DefaultDestinationSettings.AnimatorWaitTimeout;

        float IDestinationSettings.JumpSpeed => _jumpSpeed;

        float IDestinationSettings.FallHorizontalSpeed => _fallHorizontalSpeed;

        float IDestinationSettings.FallAcceleration => _fallAcceleration;

        LayerMask IDestinationSettings.GroundLayers => _groundLayers;

        float IDestinationSettings.ApproximateSearchDistance => _approximateSearchDistance;

        // The profile lists are resolved on every read; DestinationController reads them through
        // CachedDestinationSettings.
        IPivotProfile[] IDestinationSettings.StationaryPivots =>
            ProfileSources.Resolve(_stationaryPivots);

        IPivotProfile[] IDestinationSettings.MovingPivots =>
            ProfileSources.Resolve(_movingPivots);

        IJumpProfile[] IDestinationSettings.Jumps =>
            ProfileSources.Resolve(_jumps);

        IStrafeJumpProfile[] IDestinationSettings.StrafeJumps =>
            ProfileSources.Resolve(_strafeJumps);

        ILandingProfile[] IDestinationSettings.JumpLandings =>
            ProfileSources.Resolve(_jumpLandings);

        ILandingProfile[] IDestinationSettings.FallLandings =>
            ProfileSources.Resolve(_fallLandings);

        float IDestinationSettings.AnimatorWaitTimeout => _animatorWaitTimeout;

        void OnValidate() => ProfileCacheVersion.Invalidate();
    }
}
