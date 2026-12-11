using FunctionalUtilities;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity.Locomotion;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Restrictions;
using UnityEngine;

namespace Development
{
    // Test actions for Default.controller's Actions layers, done the way a game system (an emote, an attack) would
    // use the package: a held action (Backflip, Dodge, Kick) takes a hold from the character's
    // MovementRestrictionsScript, with root motion (which holds Locomotion, pauses a trip and turns root motion on, in
    // that order), fires its trigger, and releases it when its Animator state exits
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

        [Tooltip("For whether a backflip landed on the ground.")]
        [SerializeField] LocomotionScript _locomotion;

        [SerializeField] MovementRestrictionsScript _restrictions;

        [Tooltip("Optional: without one, a backflip off a ledge doesn't ragdoll.")]
        [SerializeField] RagdollScript _ragdoll;

        [Tooltip("A held action whose state never exits (no behaviour on it) is given up after this long " +
                 "(seconds), so it can't hold the character for good.")]
        [SerializeField] float _timeout = 5f;

        Animator _animator;
        MovementRestriction _restriction;
        float _elapsed;

        // The held action playing, or null.
        string _current;

        // The held action playing, for the inspector.
        public ValueMaybe<string> Current => ValueMaybe.NotNull(_current);

        public bool IsRestricting => _restriction != null;

        public bool IsCarrying => _animator != null && _animator.GetBool(CarryParameter);

        void Awake()
        {
            _animator = GetComponent<Animator>();

            ComponentRefHelper.EnsureRootHierarchyComponent(ref _locomotion, nameof(_locomotion), this);

            if (_restrictions == null)
                _restrictions = FindRestrictions();

            if (_ragdoll == null)
                _ragdoll = GetComponentInParent<RagdollScript>();
        }

        // Anywhere on the character: under its root, the motor's GameObject (the character setup tool puts
        // MovementRestrictionsScript on a child of it), else in the parents.
        MovementRestrictionsScript FindRestrictions()
        {
            var motor = GetComponentInParent<CharacterMotorScript>();

            var restrictions = motor != null
                ? motor.GetComponentInChildren<MovementRestrictionsScript>(includeInactive: true)
                : GetComponentInParent<MovementRestrictionsScript>();

            if (restrictions == null)
                Debug.LogError($"No {nameof(MovementRestrictionsScript)} on the character.", this);

            return restrictions;
        }

        void Update()
        {
            if (_current == null)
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

            Debug.LogWarning($"'{_current}' didn't end within {_timeout} s - giving it up. " +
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
            if (_current != nameof(Backflip) || _locomotion.LocomotionController.IsGrounded)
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
            if (_current != null)
            {
                Debug.LogWarning($"'{_current}' is still playing.", this);
                return;
            }

            // Nothing would play it, or end it.
            if (!_animator.isActiveAndEnabled)
            {
                Debug.LogWarning($"Can't perform '{actionName}': the Animator is off.", this);
                return;
            }

            if (_restrictions == null)
            {
                Debug.LogWarning($"Can't perform '{actionName}': no {nameof(MovementRestrictionsScript)}.", this);
                return;
            }

            _current = actionName;
            _elapsed = 0f;

            _restriction = _restrictions.MovementRestrictions.Hold(useGravity, applyRootMotion: true);
            _animator.SetTrigger(trigger);
        }

        void EndHeldAction()
        {
            if (_current == null)
                return;

            _current = null;

            // Turns root motion off again, as the restrictions turned it on.
            _restriction?.Release();
            _restriction = null;
        }
    }
}
