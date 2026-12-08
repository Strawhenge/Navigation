using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;

namespace Development
{
    // Test actions for Default.controller's Actions layers, done the way a game system (an emote, an attack) would
    // use the package: a held action (Backflip, Dodge, Kick) takes a LocomotionHold and a DestinationPause, turns
    // root motion on and fires its trigger, and gives all three back when its Animator state exits
    // (DevelopmentActionStateMachineBehaviour on each held action's state). Backflip's root motion moves the
    // character up and down itself, so it holds without gravity. Upper body actions (Wave, Carry) only drive the
    // Animator, to see the movement systems with the upper body doing something else. A backflip off a ledge
    // ragdolls the character when its feet would touch down (OnBackflipLanded, from an animation event).
    //
    // Goes on the Animator's GameObject. The inspector has play-mode buttons.
    [RequireComponent(typeof(Animator))]
    public class DevelopmentActionScript : MonoBehaviour
    {
        static readonly int BackflipTrigger = Animator.StringToHash("Action Backflip");
        static readonly int DodgeTrigger = Animator.StringToHash("Action Dodge");
        static readonly int KickTrigger = Animator.StringToHash("Action Kick");
        static readonly int WaveTrigger = Animator.StringToHash("Action Wave");
        static readonly int CarryParameter = Animator.StringToHash("Action Carry");

        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Optional: without one, trips aren't paused.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("Optional: without one, a backflip off a ledge doesn't ragdoll.")]
        [SerializeField] RagdollScript _ragdoll;

        [Tooltip("A held action whose state never exits (no behaviour on it) is given up after this long " +
                 "(seconds), so it can't hold the character for good.")]
        [SerializeField] float _timeout = 5f;

        Animator _animator;
        LocomotionHold _hold;
        DestinationPause _pause;
        float _elapsed;

        // The held action playing, for the inspector. Null for none.
        public string Current { get; private set; }

        public bool IsHoldingLocomotion => _hold != null;

        public bool IsPausingDestination => _pause != null;

        public bool IsCarrying => _animator != null && _animator.GetBool(CarryParameter);

        void Awake()
        {
            _animator = GetComponent<Animator>();

            ComponentRefHelper.EnsureRootHierarchyComponent(ref _locomotion, nameof(_locomotion), this);

            if (_destination == null)
                _destination = FindDestination();

            if (_ragdoll == null)
                _ragdoll = GetComponentInParent<RagdollScript>();
        }

        // Anywhere on the character: under its root, the motor's GameObject (the character setup tool puts
        // DestinationScript on a child of a child of it), else in the parents.
        DestinationScript FindDestination()
        {
            var motor = GetComponentInParent<CharacterMotorScript>();

            return motor != null
                ? motor.GetComponentInChildren<DestinationScript>(includeInactive: true)
                : GetComponentInParent<DestinationScript>();
        }

        void Update()
        {
            if (Current == null)
                return;

            // Turned off mid-action (ragdolled, say): its state won't exit, and turning it on again starts it from
            // its default states, so the action is over.
            if (!_animator.isActiveAndEnabled)
            {
                EndHeldAction();
                return;
            }

            _elapsed += Time.deltaTime;
            if (_elapsed < _timeout)
                return;

            Debug.LogWarning($"'{Current}' didn't end within {_timeout} s - giving it up. " +
                             $"Is {nameof(DevelopmentActionStateMachineBehaviour)} on its state?", this);
            EndHeldAction();
        }

        // A hold left held would hold the character for good.
        void OnDisable() => EndHeldAction();

        public void Backflip() => PerformHeldAction(nameof(Backflip), BackflipTrigger, useGravity: false);

        public void Dodge() => PerformHeldAction(nameof(Dodge), DodgeTrigger, useGravity: true);

        public void Kick() => PerformHeldAction(nameof(Kick), KickTrigger, useGravity: true);

        public void Wave() => _animator.SetTrigger(WaveTrigger);

        public void SetCarrying(bool carrying) => _animator.SetBool(CarryParameter, carrying);

        // An animation event on the Backflip clip, where the feet touch down. Held without gravity, the character
        // doesn't fall, so off a ledge it lands in mid-air: with no ground under it, it ragdolls. Only while a
        // backflip is playing, as the event also fires while the clip blends out or is previewed.
        public void OnBackflipLanded()
        {
            if (Current != nameof(Backflip) || _locomotion.LocomotionController.IsGrounded)
                return;

            if (_ragdoll == null)
            {
                Debug.LogWarning("Backflip landed off the ground, but there's no ragdoll to turn on.", this);
                return;
            }

            _ragdoll.RagdollOn();

            // The Animator is off now, so its state won't exit.
            EndHeldAction();
        }

        // Called by DevelopmentActionStateMachineBehaviour as a held action's state exits.
        internal void OnHeldActionStateExited() => EndHeldAction();

        void PerformHeldAction(string actionName, int trigger, bool useGravity)
        {
            if (Current != null)
            {
                Debug.LogWarning($"'{Current}' is still playing.", this);
                return;
            }

            // Nothing would play it, or end it.
            if (!_animator.isActiveAndEnabled)
            {
                Debug.LogWarning($"Can't perform '{actionName}': the Animator is off.", this);
                return;
            }

            Current = actionName;
            _elapsed = 0f;

            // Before root motion is turned on: the hold cancels a pivot, which turns root motion off.
            _hold = _locomotion.LocomotionController.Hold(useGravity);

            if (_destination != null)
                _pause = _destination.DestinationController.Pause();

            _animator.applyRootMotion = true;
            _animator.SetTrigger(trigger);
        }

        void EndHeldAction()
        {
            if (Current == null)
                return;

            Current = null;

            if (_animator != null)
                _animator.applyRootMotion = false;

            _hold?.Release();
            _hold = null;

            _pause?.Release();
            _pause = null;
        }
    }
}
