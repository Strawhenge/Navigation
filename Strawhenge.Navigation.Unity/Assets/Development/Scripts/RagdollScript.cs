using Strawhenge.Common.Unity.Helpers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Development
{
    // Put on the character's root. Switches the character between animated and ragdoll. The ragdoll is every
    // Rigidbody below this object (as the Ragdoll Wizard sets it up), with the colliders on the same
    // GameObjects. While animated, the bodies are kinematic and their colliders are off, so they don't block
    // the CharacterController or get hit by the destination's ledge check. While ragdolled, the root follows the
    // body, so what's on it (the NavMeshObstacle, the camera's target) stays with the character.
    public class RagdollScript : MonoBehaviour
    {
        const float GroundProbeHeight = 1f;
        const float GroundProbeDistance = 3f;
        const int GroundProbeBufferSize = 16;
        const float MinFollowDistance = 0.001f;

        [SerializeField] Animator _animator;

        // The pelvis body. Without one, the Animator's hips bone is used (humanoid rigs only).
        [SerializeField] Rigidbody _hips;

        // Searched below the hips when getting up. Leave out the character's own layers.
        [SerializeField] LayerMask _groundLayers = ~0;

        // Given to every body as the ragdoll starts, relative to the character's facing: (0, 2, -4) knocks it
        // back. Zero just drops it.
        [SerializeField] Vector3 _launchVelocity;

        readonly List<Rigidbody> _bodies = new();
        readonly List<Collider> _colliders = new();
        readonly List<Vector3> _bodyPositions = new();
        readonly List<Quaternion> _bodyRotations = new();
        readonly RaycastHit[] _groundHits = new RaycastHit[GroundProbeBufferSize];

        public event Action RagdollChanged;

        public bool IsRagdolled { get; private set; }

        void Awake()
        {
            ComponentRefHelper.EnsureHierarchyComponent(ref _animator, nameof(_animator), this);

            GetComponentsInChildren(includeInactive: true, _bodies);

            // Only the bones: a body on the root itself isn't part of the ragdoll.
            var rootBody = GetComponent<Rigidbody>();
            if (rootBody != null)
                _bodies.Remove(rootBody);

            foreach (var body in _bodies)
                _colliders.AddRange(body.GetComponents<Collider>());

            if (_bodies.Count == 0)
                Debug.LogWarning("No Rigidbodies found below this object - set up the ragdoll first.", this);

            if (_hips == null)
                ResolveHips();

            SetBodiesActive(false);
        }

        void FixedUpdate()
        {
            if (IsRagdolled && _hips != null)
                FollowBody();
        }

        public void RagdollOn()
        {
            if (IsRagdolled)
                return;

            if (_animator != null)
                _animator.enabled = false;

            SetBodiesActive(true);

            var launchVelocity = transform.TransformDirection(_launchVelocity);
            foreach (var body in _bodies)
                body.velocity = launchVelocity;

            IsRagdolled = true;
            RagdollChanged?.Invoke();
        }

        // The bones are children of the root and snap back to it when the Animator starts again, so the root
        // is moved first to the ground below where the hips ended up. Its rotation is kept.
        public void RagdollOff()
        {
            if (!IsRagdolled)
                return;

            var hipsPosition = _hips != null ? _hips.position : transform.position;

            SetBodiesActive(false);

            transform.position = FindGround(hipsPosition);

            if (_animator != null)
                _animator.enabled = true;

            IsRagdolled = false;
            RagdollChanged?.Invoke();
        }

        // Moves the root to the ground below the hips, or to the hips while there's no ground near (a fall), keeping
        // its rotation. The bones are its children, so moving it would carry the ragdoll along: their poses are put
        // back afterwards, parents first (the order GetComponentsInChildren lists them), as moving a parent moves its
        // children. The bodies' own poses are set too, so interpolation doesn't blend from where they were carried.
        void FollowBody()
        {
            var hipsPosition = _hips.position;
            var target = TryFindGround(hipsPosition, out var ground) ? ground : hipsPosition;

            if ((target - transform.position).sqrMagnitude < MinFollowDistance * MinFollowDistance)
                return;

            _bodyPositions.Clear();
            _bodyRotations.Clear();

            foreach (var body in _bodies)
            {
                _bodyPositions.Add(body.position);
                _bodyRotations.Add(body.rotation);
            }

            transform.position = target;

            for (var i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                body.transform.SetPositionAndRotation(_bodyPositions[i], _bodyRotations[i]);
                body.position = _bodyPositions[i];
                body.rotation = _bodyRotations[i];
            }
        }

        void SetBodiesActive(bool active)
        {
            foreach (var body in _bodies)
                body.isKinematic = !active;

            foreach (var collider in _colliders)
                collider.enabled = active;
        }

        Vector3 FindGround(Vector3 position) =>
            TryFindGround(position, out var ground) ? ground : position;

        // The nearest hit below that isn't part of the character: while ragdolled its colliders are on, and the
        // probe would otherwise land on its own legs.
        bool TryFindGround(Vector3 position, out Vector3 ground)
        {
            var origin = position + (Vector3.up * GroundProbeHeight);

            var count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                _groundHits,
                GroundProbeHeight + GroundProbeDistance,
                _groundLayers,
                QueryTriggerInteraction.Ignore);

            var nearest = float.MaxValue;
            ground = position;

            for (var i = 0; i < count; i++)
            {
                var hit = _groundHits[i];

                if (hit.distance >= nearest || hit.transform.IsChildOf(transform))
                    continue;

                nearest = hit.distance;
                ground = hit.point;
            }

            return nearest < float.MaxValue;
        }

        void ResolveHips()
        {
            Debug.LogWarning($"'{nameof(_hips)}' not set - using the Animator's hips bone.", this);

            var hipsBone = _animator != null && _animator.isHuman
                ? _animator.GetBoneTransform(HumanBodyBones.Hips)
                : null;

            if (hipsBone != null)
                _hips = hipsBone.GetComponent<Rigidbody>();

            if (_hips == null)
                Debug.LogWarning("No hips Rigidbody found - getting up leaves the character where it started.", this);
        }
    }
}
