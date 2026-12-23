using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Restrictions
{
    // The character's MovementRestrictions: what consumers call when something else takes charge of the character's
    // movement (see MovementRestrictions). Every restriction held is released when this is disabled or destroyed, so a
    // pooled or destroyed character never leaves a trip paused or Locomotion held.
    //
    // Goes on the character's root or a child of it, beside FacingScript and WarpScript. LocomotionScript,
    // DestinationScript and the Animator are each optional; if not set, the scripts are looked for on this GameObject
    // and its children, and the Animator there or on its parents (the character setup tool sets them).
    // LocomotionToggleScript reads it to turn Locomotion off while it's disabled.
    public sealed partial class MovementRestrictionsScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string LocomotionFieldName = nameof(_locomotion);
        internal const string DestinationFieldName = nameof(_destination);
        internal const string AnimatorFieldName = nameof(_animator);
        internal const string LoggerFieldName = nameof(_logger);

        [Tooltip("Found on this GameObject or its children if not set. Optional.")]
        [SerializeField] LocomotionScript _locomotion;

        [Tooltip("Found on this GameObject or its children if not set. Optional.")]
        [SerializeField] DestinationScript _destination;

        [Tooltip("Turned to root motion by holds that ask for it. Found on this GameObject, its children or its " +
                 "parents if not set. Optional.")]
        [SerializeField] Animator _animator;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        ILogger _unityLogger;
        MovementRestrictions _restrictions;

        public MovementRestrictions MovementRestrictions => _restrictions ??= Create();

        ILogger Logger => _loggerOverride ?? (_logger != null
            ? _logger.Logger
            : _unityLogger ??= new UnityLogger(gameObject));

        void Awake()
        {
            _restrictions ??= Create();
        }

        // A restriction left held would keep the character restricted for good.
        void OnDisable()
        {
            _restrictions?.ReleaseAll();
        }

        MovementRestrictions Create()
        {
            if (_locomotion == null)
                _locomotion = GetComponentInChildren<LocomotionScript>(includeInactive: true);

            if (_destination == null)
                _destination = GetComponentInChildren<DestinationScript>(includeInactive: true);

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>(includeInactive: true);

            if (_animator == null)
                _animator = GetComponentInParent<Animator>();

            return new MovementRestrictions(
                _locomotion != null ? _locomotion.LocomotionController : Maybe.None<LocomotionController>(),
                _destination != null ? _destination.DestinationController : Maybe.None<DestinationController>(),
                _animator != null ? _animator : Maybe.None<Animator>(),
                Logger);
        }
    }
}