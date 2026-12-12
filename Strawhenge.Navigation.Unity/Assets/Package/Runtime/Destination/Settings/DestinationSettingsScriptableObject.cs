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