using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Helpers;
using Strawhenge.Navigation.Unity;
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Development
{
    // Test actions, done the way a game system (an emote, an attack) would use the package: a held action takes a
    // LocomotionHold and a DestinationPause, turns root motion on and fires its trigger, and gives all three back
    // when its Animator state exits (DevelopmentActionStateMachineBehaviour on each held action's state). Upper body
    // actions only drive the Animator, to see the movement systems with the upper body doing something else.
    //
    // Goes on the Animator's GameObject. The inspector has play-mode buttons.
    [RequireComponent(typeof(Animator))]
    public class DevelopmentActionScript : MonoBehaviour
    {
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Optional: without one, trips aren't paused.")]
        [SerializeField] DestinationScript _destination;

        [SerializeField] DevelopmentHeldAction[] _heldActions;

        [Tooltip("Animator triggers for upper body actions (Wave). They don't hold anything.")]
        [SerializeField] string[] _upperBodyTriggers;

        [Tooltip("The Animator bool for carrying, turned on and off.")]
        [SerializeField] string _carryParameter = "Action Carry";

        [Tooltip("A held action whose state never exits (no behaviour on it, or no state for its trigger) is given " +
                 "up after this long (seconds), so it can't hold the character for good.")]
        [SerializeField] float _timeout = 5f;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        Animator _animator;
        ILogger _log;
        LocomotionHold _hold;
        DestinationPause _pause;
        DevelopmentHeldAction _current;
        float _elapsed;

        // For the inspector.
        public DevelopmentHeldAction[] HeldActions => _heldActions;

        public string[] UpperBodyTriggers => _upperBodyTriggers;

        public DevelopmentHeldAction Current => _current;

        public LocomotionHold Hold => _hold;

        public DestinationPause Pause => _pause;

        public bool IsCarrying => _animator != null && _animator.GetBool(_carryParameter);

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
            if (_current == null)
                return;

            _elapsed += Time.deltaTime;
            if (_elapsed < _timeout)
                return;

            _log.LogWarning($"Held action '{_current.Name}' didn't end within {_timeout} s - giving it up. " +
                            $"Is {nameof(DevelopmentActionStateMachineBehaviour)} on its state?");
            EndHeldAction();
        }

        // A hold left held would hold the character for good.
        void OnDisable() => EndHeldAction();

        public void PerformHeldAction(int index)
        {
            if (_current != null)
            {
                _log.LogWarning($"'{_current.Name}' is still playing.");
                return;
            }

            if (_heldActions == null || index < 0 || index >= _heldActions.Length)
                return;

            _current = _heldActions[index];
            _elapsed = 0f;

            // Before root motion is turned on: the hold cancels a pivot, which turns root motion off.
            _hold = _locomotion.LocomotionController.Hold(_current.UseGravity);

            if (_destination != null)
                _pause = _destination.DestinationController.Pause();

            _animator.applyRootMotion = true;
            _animator.SetTrigger(_current.Trigger);
        }

        public void PerformUpperBodyAction(int index)
        {
            if (_upperBodyTriggers == null || index < 0 || index >= _upperBodyTriggers.Length)
                return;

            _animator.SetTrigger(_upperBodyTriggers[index]);
        }

        public void SetCarrying(bool carrying) => _animator.SetBool(_carryParameter, carrying);

        // Called by DevelopmentActionStateMachineBehaviour as a held action's state exits.
        internal void OnHeldActionStateExited() => EndHeldAction();

        void EndHeldAction()
        {
            if (_current == null)
                return;

            _current = null;

            if (_animator != null)
                _animator.applyRootMotion = false;

            _hold?.Release();
            _hold = null;

            _pause?.Release();
            _pause = null;
        }
    }
}
