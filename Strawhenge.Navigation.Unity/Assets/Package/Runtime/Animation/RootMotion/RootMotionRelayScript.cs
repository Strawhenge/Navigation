using Strawhenge.Navigation.Unity.Locomotion.Motors;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Animation.RootMotion
{
    // Put on the Animator's GameObject (the character's root or a child). Hands the Animator's root motion to the
    // character's motor when it's an IRootMotionHandler (the rigidbody motor is), so it can move the character by
    // it. Having OnAnimatorMove means the Animator never applies root motion itself, so this does what it would:
    // nothing while applyRootMotion is off, and the built-in root motion when the motor doesn't take it. Characters
    // without one keep the Animator's own. Motors know nothing about it.
    //
    // The built-in root motion moves the Animator's own GameObject, which is the character only when the Animator is
    // on its root. With the Animator on a child of it, root motion the motor doesn't take (Destination's pivots, as
    // the motor is off while Destination moves the character) moves the root instead, so the model stays on it.
    [RequireComponent(typeof(Animator))]
    public sealed class RootMotionRelayScript : MonoBehaviour
    {
        [Tooltip("Optional: found in the parents if not set.")]
        [SerializeField] CharacterMotorScript _motor;

        // For the editor, which sets it when it adds the relay.
        internal const string MotorFieldName = nameof(_motor);

        Animator _animator;
        IRootMotionHandler _handler;

        // The character's root (the motor's or NavMeshAgent's GameObject) while the Animator is on a child of it; null
        // with the Animator on the root, or without either.
        Transform _root;

        void Awake()
        {
            _animator = GetComponent<Animator>();

            if (_motor == null)
                _motor = GetComponentInParent<CharacterMotorScript>();

            // Null for a motor that doesn't take root motion.
            _handler = _motor != null ? _motor.Motor as IRootMotionHandler : null;

            _root = CharacterRoot.Find(this).HasSome(out var root) && root != transform ? root : null;
        }

        void OnAnimatorMove()
        {
            // ApplyBuiltinRootMotion applies root motion even with applyRootMotion off. On a Rigidbody it would end
            // up in the body's velocity every frame, and the idle or walk clip's root motion would keep it moving.
            if (!_animator.applyRootMotion)
                return;

            if (!TryApplyRootMotion(_animator.deltaPosition, _animator.deltaRotation))
                _animator.ApplyBuiltinRootMotion();
        }

        // A frame's root motion, to the motor if it takes it, else to the character's root when the Animator is on a
        // child of it. False when neither takes it: the Animator's own root motion is what's wanted then, as it moves
        // its GameObject, the root. (Only OnAnimatorMove may apply that, so it's left to the caller.)
        internal bool TryApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
        {
            if (_handler != null && _handler.TryApplyRootMotion(deltaPosition, deltaRotation))
                return true;

            if (_root == null)
                return false;

            _root.SetPositionAndRotation(_root.position + deltaPosition, deltaRotation * _root.rotation);
            return true;
        }
    }
}
