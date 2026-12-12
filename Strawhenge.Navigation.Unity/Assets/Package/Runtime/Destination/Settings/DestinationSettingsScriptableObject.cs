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
        // The same settings as inline ones, drawn as if they were this asset's own fields.
        [SerializeField, Flatten] SerializedDestinationSettings _settings = new();

        // The settings' fields before they moved into _settings, kept only for Strawhenge → Common → Migrate To
        // Nested Field to copy from. To be removed once every asset is migrated.
#pragma warning disable CS0169 // Read only by the migration tool, through serialization.
        [SerializeField, HideInInspector] float _jumpSpeed;
        [SerializeField, HideInInspector] float _fallHorizontalSpeed;
        [SerializeField, HideInInspector] float _fallAcceleration;
        [SerializeField, HideInInspector] LayerMask _groundLayers;
        [SerializeField, HideInInspector] float _approximateSearchDistance;
        [SerializeField, HideInInspector] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _stationaryPivots;
        [SerializeField, HideInInspector] SerializedSource<
            IPivotProfile,
            SerializedPivotProfile,
            PivotProfileScriptableObject>[] _movingPivots;
        [SerializeField, HideInInspector] SerializedSource<
            IJumpProfile,
            SerializedJumpProfile,
            JumpProfileScriptableObject>[] _jumps;
        [SerializeField, HideInInspector] SerializedSource<
            IStrafeJumpProfile,
            SerializedStrafeJumpProfile,
            StrafeJumpProfileScriptableObject>[] _strafeJumps;
        [SerializeField, HideInInspector] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _jumpLandings;
        [SerializeField, HideInInspector] SerializedSource<
            ILandingProfile,
            SerializedLandingProfile,
            LandingProfileScriptableObject>[] _fallLandings;
        [SerializeField, HideInInspector] float _animatorWaitTimeout;
#pragma warning restore CS0169

        IDestinationSettings Settings => _settings;

        // The profile lists are resolved on every read; DestinationController reads them through
        // CachedDestinationSettings.
        float IDestinationSettings.JumpSpeed => Settings.JumpSpeed;

        float IDestinationSettings.FallHorizontalSpeed => Settings.FallHorizontalSpeed;

        float IDestinationSettings.FallAcceleration => Settings.FallAcceleration;

        LayerMask IDestinationSettings.GroundLayers => Settings.GroundLayers;

        float IDestinationSettings.ApproximateSearchDistance => Settings.ApproximateSearchDistance;

        IPivotProfile[] IDestinationSettings.StationaryPivots => Settings.StationaryPivots;

        IPivotProfile[] IDestinationSettings.MovingPivots => Settings.MovingPivots;

        IJumpProfile[] IDestinationSettings.Jumps => Settings.Jumps;

        IStrafeJumpProfile[] IDestinationSettings.StrafeJumps => Settings.StrafeJumps;

        ILandingProfile[] IDestinationSettings.JumpLandings => Settings.JumpLandings;

        ILandingProfile[] IDestinationSettings.FallLandings => Settings.FallLandings;

        float IDestinationSettings.AnimatorWaitTimeout => Settings.AnimatorWaitTimeout;

        void OnValidate() => ProfileCacheVersion.Invalidate();
    }
}