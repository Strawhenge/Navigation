using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;
using UnityEngine.Serialization;

namespace Development
{
    // Pauses the development character's trips while it's ragdolled, or while 'Paused' is ticked in the inspector
    // (which can be changed in play mode), as something in a game might. Holds one DestinationPause while either
    // applies, and releases it when neither does, or when this is disabled or destroyed.
    public class DevelopmentDestinationPauseScript : MonoBehaviour
    {
        [SerializeField] DestinationScript _destination;
        [SerializeField] RagdollScript _ragdoll;

        [Tooltip("Pauses the character's trips, as if something in the game prevented it navigating.")]
        [FormerlySerializedAs("_cannotNavigate")]
        [SerializeField] bool _paused;

        DestinationPause _pause;

        bool IsRagdolled => _ragdoll != null && _ragdoll.IsRagdolled;

        void Awake()
        {
            ComponentRefHelper.EnsureRootHierarchyComponent(ref _destination, nameof(_destination), this);
            ComponentRefHelper.EnsureRootHierarchyComponent(ref _ragdoll, nameof(_ragdoll), this);

            if (_ragdoll != null)
                _ragdoll.RagdollChanged += Refresh;
        }

        void OnEnable() => Refresh();

        void OnDisable() => ReleasePause();

        void OnDestroy()
        {
            if (_ragdoll != null)
                _ragdoll.RagdollChanged -= Refresh;
        }

        // 'Paused' changed in play mode.
        void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
                Refresh();
        }

        void Refresh()
        {
            if (_destination == null)
                return;

            var shouldPause = _paused || IsRagdolled;

            if (shouldPause && _pause == null)
                _pause = _destination.DestinationController.Pause();
            else if (!shouldPause)
                ReleasePause();
        }

        void ReleasePause()
        {
            _pause?.Release();
            _pause = null;
        }
    }
}
