using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Development
{
    // Test actions for Default.controller's Actions layers, done the way a game system (an emote, an attack) would
    // use the package: a held action (Backflip, Dodge, Kick) takes a LocomotionHold and a DestinationPause, turns
    // root motion on and fires its trigger, and gives all three back when its Animator state exits
    // (DevelopmentActionStateMachineBehaviour on each held action's state). Backflip's root motion moves the
    // character up and down itself, so it holds without gravity. Upper body actions (Wave, Carry) only drive the
    // Animator, to see the movement systems with the upper body doing something else.
    //
    // Goes on the Animator's GameObject. The inspector has play-mode buttons.
    [RequireComponent(typeof(Animator))]
    public class DevelopmentActionScript : MonoBehaviour
    {
        const string BackflipTrigger = "Action Backflip";
        const string DodgeTrigger = "Action Dodge";
        const string KickTrigger = "Action Kick";
        const string WaveTrigger = "Action Wave";
        const string CarryParameter = "Action Carry";

        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Optional: without one, trips aren't paused.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("A held action whose state never exits (no behaviour on it) is given up after this long " +
                 "(seconds), so it can't hold the character for good.")]
        [SerializeField] float _timeout = 5f;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        Animator _animator;
        ILogger _log;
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
            _log = _logger != null ? _logger.Logger : new UnityLogger(gameObject);

            ComponentRefHelper.EnsureRootHierarchyComponent(ref _locomotion, nameof(_locomotion), this);

            if (_destination == null)
                _destination = GetComponentInParent<DestinationScript>();
        }

        void Update()
        {
            if (Current == null)
                return;

            _elapsed += Time.deltaTime;
            if (_elapsed < _timeout)
                return;

            _log.LogWarning($"'{Current}' didn't end within {_timeout} s - giving it up. " +
                            $"Is {nameof(DevelopmentActionStateMachineBehaviour)} on its state?");
            EndHeldAction();
        }

        // A hold left held would hold the character for good.
        void OnDisable() => EndHeldAction();

        public void Backflip() => PerformHeldAction(nameof(Backflip), BackflipTrigger, useGravity: false);

        public void Dodge() => PerformHeldAction(nameof(Dodge), DodgeTrigger, useGravity: true);

        public void Kick() => PerformHeldAction(nameof(Kick), KickTrigger, useGravity: true);

        public void Wave() => _animator.SetTrigger(WaveTrigger);

        public void SetCarrying(bool carrying) => _animator.SetBool(CarryParameter, carrying);

        // Called by DevelopmentActionStateMachineBehaviour as a held action's state exits.
        internal void OnHeldActionStateExited() => EndHeldAction();

        void PerformHeldAction(string actionName, string trigger, bool useGravity)
        {
            if (Current != null)
            {
                _log.LogWarning($"'{Current}' is still playing.");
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
