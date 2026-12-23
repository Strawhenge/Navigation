using Strawhenge.Navigation.Unity.Animation.RootMotion;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Locomotion.Motors.CharacterController
{
    // Root motion (from a RootMotionRelayScript) goes through the CharacterController, so it collides: all of it,
    // except while locomotion is held with gravity, when only its horizontal part and turn do, and gravity owns the
    // height. Without a relay the Animator's own root motion moves it through the CharacterController all the same,
    // height included.
    sealed class CharacterControllerMotor : ICharacterMotor, IRootMotionHandler
    {
        // How far up inside the capsule the ground probe starts, so it finds ground it's already touching, and how
        // much smaller than the capsule it is, so it doesn't catch walls.
        const float ProbeCastOffset = 0.05f;
        const float ProbeRadiusScale = 0.9f;

        readonly UnityEngine.CharacterController _characterController;
        readonly ICharacterControllerMotorSettings _settings;
        readonly Transform _transform;
        readonly RaycastHit[] _probeHits = new RaycastHit[32];

        // Where the last move left the character, and whether it was grounded then. Anywhere else, or with
        // isGrounded changed, something else has moved it since (a pivot's root motion), and isGrounded is out of
        // date.
        Vector3 _positionAfterMove;
        bool _groundedAfterMove;
        bool _hasMoved;

        // As the last step said: locomotion is held (LocomotionStep.IsHeld), with gravity.
        bool _isHeldWithGravity;

        // The ground probe's mask, for the layer it was worked out for (-1 for none yet). Worked out again only when
        // the character's layer changes, as the probe runs every frame while root motion moves the character (holds,
        // pivots). A change to the physics collision matrix while running isn't picked up.
        int _collisionMaskLayer = -1;
        int _collisionMask;

        public CharacterControllerMotor(
            UnityEngine.CharacterController characterController,
            ICharacterControllerMotorSettings settings)
        {
            _characterController = characterController;
            _settings = settings;
            _transform = characterController.transform;
        }

        public Vector3 Position => _transform.position;

        public Quaternion Rotation => _transform.rotation;

        // The CharacterController keeps the velocity of its last Move.
        public Vector3 Velocity => _characterController.velocity;

        // As of the last move, unless something else has moved the character since: then the ground below it is
        // looked for. A pivot's root motion moves it without pushing into the ground (through the
        // CharacterController, so isGrounded turns false even on flat ground), and locomotion needs to know when
        // that carries it off a ledge.
        public bool IsGrounded => IsAsTheLastMoveLeftIt
            ? _characterController.isGrounded
            : ProbeForGround();

        public MotorUpdateMode UpdateMode => MotorUpdateMode.Update;

        // Root motion that doesn't move the character (the start of a turn blended from an in-place clip) still
        // goes through CharacterController.Move, which turns isGrounded false, so a change in it counts as being
        // moved too.
        bool IsAsTheLastMoveLeftIt =>
            _hasMoved &&
            _transform.position == _positionAfterMove &&
            _characterController.isGrounded == _groundedAfterMove;

        public void SetActive(bool active)
        {
            _characterController.enabled = active;
            _hasMoved = false;
        }

        public void SetRotation(Quaternion rotation)
        {
            _transform.rotation = rotation;
        }

        public void Warp(Vector3 position, Quaternion rotation)
        {
            // An enabled CharacterController keeps the position it had, and its next Move would start from there
            // (unless the project syncs transforms automatically). Turned off and on again, it picks up the new one.
            var wasEnabled = _characterController.enabled;
            _characterController.enabled = false;
            _transform.SetPositionAndRotation(position, rotation);
            _characterController.enabled = wasEnabled;

            // Not where the last move left it, so IsGrounded looks for ground at the new position.
            _hasMoved = false;
        }

        public MotorMoveResult Move(LocomotionStep step, float deltaTime)
        {
            _isHeldWithGravity = step.IsHeld && step.HeldWithGravity;

            if (step.IsHeld)
                return MoveHeld(step, deltaTime);

            // Only when it changed: each write notifies the whole hierarchy and syncs its colliders.
            if (step.Rotation != _transform.rotation)
                _transform.rotation = step.Rotation;

            var velocity = step.Velocity;

            // Locomotion asks for no speed down while grounded; push into the ground so isGrounded stays true.
            if (IsGrounded && velocity.y <= 0f)
                velocity.y = GetGroundedPush(velocity);

            var collisionFlags = _characterController.Move(velocity * deltaTime);

            _positionAfterMove = _transform.position;
            _groundedAfterMove = _characterController.isGrounded;
            _hasMoved = true;

            return new MotorMoveResult(
                blockedSideways: (collisionFlags & CollisionFlags.Sides) != 0);
        }

        // Something else moves and turns the character: with gravity, only the drop (pushing into the ground while
        // grounded, so isGrounded stays true); without, nothing.
        MotorMoveResult MoveHeld(LocomotionStep step, float deltaTime)
        {
            if (!step.HeldWithGravity)
                return default;

            var velocity = new Vector3(0f, step.Velocity.y, 0f);

            if (IsGrounded && velocity.y <= 0f)
                velocity.y = _settings.GroundedPush;

            var collisionFlags = _characterController.Move(velocity * deltaTime);

            _positionAfterMove = _transform.position;
            _groundedAfterMove = _characterController.isGrounded;
            _hasMoved = true;

            return new MotorMoveResult(
                blockedSideways: (collisionFlags & CollisionFlags.Sides) != 0);
        }

        // A frame of the Animator's root motion, through the CharacterController. Not taken while off (the
        // CharacterController is disabled then, and something else moves the character): the Animator applies it.
        public bool TryApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
        {
            if (!_characterController.enabled)
                return false;

            if (_isHeldWithGravity)
                deltaPosition.y = 0f;

            _transform.rotation = deltaRotation * _transform.rotation;
            _characterController.Move(deltaPosition);
            return true;
        }

        // At least enough to follow any walkable slope (and crest) at this speed: a fixed push can't keep up going
        // downhill fast, and the character would fly off. Pushing harder into the ground does nothing, as the
        // CharacterController stops there.
        float GetGroundedPush(Vector3 velocity)
        {
            var horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            var slopePush = -horizontalSpeed * Mathf.Tan(_characterController.slopeLimit * Mathf.Deg2Rad);
            return Mathf.Min(_settings.GroundedPush, slopePush);
        }

        // Ground within the step offset below the capsule (so a pivot that steps down a stair still counts), on
        // anything the character collides with apart from its own colliders (a ragdoll's).
        bool ProbeForGround()
        {
            if (!_characterController.enabled)
                return false;

            var scale = _transform.lossyScale;
            var radius = _characterController.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            var halfHeight = Mathf.Max(_characterController.height * Mathf.Abs(scale.y) * 0.5f, radius);
            var centre = _transform.TransformPoint(_characterController.center);
            var bottomSphereCentre = centre + Vector3.down * (halfHeight - radius);

            var probeRadius = radius * ProbeRadiusScale;
            var origin = bottomSphereCentre + Vector3.up * ProbeCastOffset;

            var distance = ProbeCastOffset +
                           (radius - probeRadius) +
                           _characterController.skinWidth +
                           _characterController.stepOffset;

            var hitCount = Physics.SphereCastNonAlloc(
                origin,
                probeRadius,
                Vector3.down,
                _probeHits,
                distance,
                GetCollisionMask(),
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < hitCount; i++)
            {
                var hitTransform = _probeHits[i].collider.transform;

                if (hitTransform != _transform && !hitTransform.IsChildOf(_transform))
                    return true;
            }

            return false;
        }

        // The layers the character's own layer collides with.
        int GetCollisionMask()
        {
            var layer = _transform.gameObject.layer;

            if (layer == _collisionMaskLayer)
                return _collisionMask;

            var mask = 0;

            for (var other = 0; other < 32; other++)
            {
                if (!Physics.GetIgnoreLayerCollision(layer, other))
                    mask |= 1 << other;
            }

            _collisionMaskLayer = layer;
            _collisionMask = mask;
            return mask;
        }
    }
}
