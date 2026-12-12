using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity.Restrictions;
using UnityEngine;

namespace Development
{
    // Disables the character's movement while it's ragdolled (MovementRestrictionsScript.Disable), which turns
    // LocomotionScript off through the LocomotionToggleScript. LocomotionScript turns its motor (here the
    // CharacterController) on and off, so otherwise it would keep the motor on and keep moving the root while the
    // ragdoll is down.
    public class RagdollLocomotionConditionsScript : MonoBehaviour
    {
        [SerializeField] RagdollScript _ragdoll;
        [SerializeField] MovementRestrictionsScript _restrictions;

        MovementRestriction _disabled;

        void Awake()
        {
            ComponentRefHelper.EnsureRootHierarchyComponent(ref _ragdoll, nameof(_ragdoll), this);
            ComponentRefHelper.EnsureRootHierarchyComponent(ref _restrictions, nameof(_restrictions), this);

            if (_ragdoll != null)
                _ragdoll.RagdollChanged += OnRagdollChanged;
        }

        void Start() => OnRagdollChanged();

        void OnDestroy()
        {
            if (_ragdoll != null)
                _ragdoll.RagdollChanged -= OnRagdollChanged;

            _disabled?.Release();
        }

        void OnRagdollChanged()
        {
            if (_ragdoll == null || _restrictions == null)
                return;

            if (_ragdoll.IsRagdolled && _disabled == null)
            {
                _disabled = _restrictions.MovementRestrictions.Disable();
            }
            else if (!_ragdoll.IsRagdolled && _disabled != null)
            {
                _disabled.Release();
                _disabled = null;
            }
        }
    }
}