using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings;
using Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver;
using Strawhenge.Navigation.Unity.Animation.Gait;
using Strawhenge.Navigation.Unity.Animation.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.MovementSource;
using System.Collections.Generic;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation
{
    // Drives the character's Animator from the active movement source. Can go anywhere on the character: on the
    // Animator's GameObject, or on a child of the character's root. It adds a MovementAnimationRelayScript to the
    // Animator's GameObject, through which the Animator's state machine behaviours (PivotStateMachineBehaviour,
    // LandingStateMachineBehaviour, the cycle offset ones) and animation events (OnJumpLaunch) reach it. What the
    // Animator's clips are like (their speeds and cycle timing) comes from the scene's
    // AnimationClipsSettingsResolverScript, by the Animator's controller, so it follows an AnimatorOverrideController
    // swapped in at runtime.
    public partial class MovementAnimationSyncScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string AnimatorFieldName = nameof(_animator);
        internal const string MovementSourceManagerFieldName = nameof(_movementSourceManager);
        internal const string LoggerFieldName = nameof(_logger);

        [Tooltip("The character's Animator. If not set, the one on this GameObject, else one found below this or " +
                 "under the character's root.")]
        [SerializeField] Animator _animator;

        [SerializeField] MovementSourceManagerScript _movementSourceManager;
        [SerializeField] float _dampeningTime = 0.1f;

        [Tooltip("How long a requested pivot or landing animation may take to start (enter its state machine) " +
                 "before it's skipped, e.g. when the controller has no transition for its ID, or no pivot or " +
                 "landing behaviour. Only counts while the Animator is on. Must be longer than the transitions " +
                 "into the pivot and landing state machines take to start.")]
        [SerializeField] float _animationStartTimeout = 0.3f;

        [Tooltip("How much slower over the ground (m/s) one foot must move than the other to count as the " +
                 "planted one, which picks a pivot's or jump's left-foot version. Below it, the foot that was " +
                 "planted stays planted, so standing still keeps the foot that last landed.")]
        [SerializeField] float _plantedFootMargin = 0.1f;

        [Tooltip("How long (seconds) 'Strafe Legs' takes to cross-fade between the Strafing tree's forward-legs and " +
                 "backward-legs clips, for strafe clips that turn the legs round going backwards. The two sets " +
                 "slide the feet while they blend, so keep it short.")]
        [SerializeField] float _strafeLegsBlendTime = 0.15f;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        ILogger _warningLogger;
        CachedAnimationClipsSettings _cachedClipsSettings;
        IAnimationClipsSettings _resolvedClipsSettings;
        IAnimationClipsSettings _clipsSettingsOverride;
        readonly HashSet<RuntimeAnimatorController> _controllersWithoutClipsSettings = new();

        Transform _leftFoot;
        Transform _rightFoot;
        PlantedFootTracker _plantedFoot;
        readonly StrafeLegs _strafeLegs = new();

        // Whether the controller has 'Strafe Legs': controllers set up before the Strafing tree could split its legs
        // don't, and setting a parameter that doesn't exist warns every frame. Found out once per controller.
        bool _isStrafeLegsParameterKnown;
        bool _hasStrafeLegsParameter;

        // What the movement source last said. Set on the Animator again every LateUpdate, as Unity resets its
        // parameters when it's turned off and on.
        bool _isJumping;
        bool _isFalling;

        // A pivot or landing requested from the Animator that hasn't started yet.
        int? _pendingPivotId;
        float _pendingPivotTime;
        int? _pendingLandingId;
        float _pendingLandingTime;
        readonly HashSet<int> _unstartedPivotIds = new();

        // A pivot or landing animation that has started and not yet ended. Cleared when it's cancelled, so
        // its end, if it still plays out, doesn't complete whatever the movement source is waiting for now.
        bool _isPivotPlaying;
        bool _isLandingPlaying;

        // The ID of the pivot playing (the version the Animator was given), while _isPivotPlaying.
        int? _playingPivotId;

        // A jump wind-up requested from the Animator, waiting for its OnJumpLaunch event.
        bool _isAwaitingJumpLaunch;

        // The controller the requests above were made to. Unity resets the Animator's state and parameters when it's
        // given another one (e.g. an AnimatorOverrideController for a weapon), so they can't finish.
        RuntimeAnimatorController _controller;
        readonly HashSet<int> _unstartedLandingIds = new();

        void Awake()
        {
            _warningLogger = _loggerOverride ?? (_logger != null
                ? _logger.Logger
                : new UnityLogger(gameObject));

            _plantedFoot = new PlantedFootTracker(_plantedFootMargin);

            // Nothing to drive: stays off, so Update and LateUpdate never run.
            if (!TryResolveAnimator())
            {
                enabled = false;
                return;
            }

            _controller = _animator.runtimeAnimatorController;
            ConnectRelay();

            // Foot bones only exist on humanoid rigs; without them the planted foot isn't known, and pivots and jumps
            // play their main version.
            if (_animator.isHuman)
            {
                _leftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                _rightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }

            SubscribeToMovement();
        }

        // Here rather than in Awake, so the scene's AnimationClipsSettingsResolverScript is found wherever it is: every
        // Awake and OnEnable has run by now.
        void Start() => RefreshClipsSettings();

        // The GameObject was deactivated (e.g. pooled), so Update stops too.
        void OnDisable()
        {
            CompleteAnimatorRequests();
            _plantedFoot.Reset();
        }

        void OnDestroy() => UnsubscribeFromMovement();

        // For the inspector, in edit mode too: the Animator set, if any.
        internal Maybe<Animator> ConfiguredAnimator => _animator != null ? _animator : Maybe.None<Animator>();

        // The ID of the pivot playing, the version the Animator was given; null while none is.
        internal int? PlayingPivotId => _isPivotPlaying ? _playingPivotId : null;

        // For the inspector: the clips settings in use, from Start.
        internal Maybe<IAnimationClipsSettings> ClipsSettings => Maybe.NotNull(_resolvedClipsSettings);

        // In place of the scene resolver's, whatever the controller, until cleared. Takes effect straight away.
        public void SetClipsSettings(IAnimationClipsSettings clipsSettings)
        {
            _clipsSettingsOverride = clipsSettings;

            // Before Start, Start resolves them.
            if (_cachedClipsSettings != null)
                RefreshClipsSettings();
        }

        // Back to the scene resolver's.
        public void ClearClipsSettings() => SetClipsSettings(null);

        // For CycleSyncStateMachineBehaviour: the clips settings' strafe phase shift, or null to use its own.
        internal float? StrafePhaseShift => _cachedClipsSettings?.StrafePhaseShift;

        // For LocomotionCycleOffsetStateMachineBehaviour: the clips settings' cycle offset for the pivot playing.
        internal bool TryGetPlayingPivotCycleOffset(out float cycleOffset)
        {
            if (PlayingPivotId is int pivotId && _cachedClipsSettings != null)
                return _cachedClipsSettings.TryGetPivotCycleOffset(pivotId, out cycleOffset);

            cycleOffset = 0;
            return false;
        }

        // Set, or on this GameObject (where it had to be before this could go elsewhere), without a warning. Else
        // below this, or anywhere under the character's root (the motor's or NavMeshAgent's GameObject).
        bool TryResolveAnimator()
        {
            if (_animator == null)
                TryGetComponent(out _animator);

            if (_animator != null)
                return true;

            _warningLogger.LogWarning($"'{nameof(_animator)}' not set - locating in the character.");

            _animator = GetComponentInChildren<Animator>(includeInactive: true);

            if (_animator == null && CharacterRoot.Find(this).HasSome(out var root))
                _animator = root.GetComponentInChildren<Animator>(includeInactive: true);

            if (_animator != null)
                return true;

            _warningLogger.LogError($"'{nameof(Animator)}' not found in the character - nothing will be animated.");
            return false;
        }

        // The Animator's state machine behaviours and animation events reach this through the
        // MovementAnimationRelayScript on its GameObject, added here if it isn't there yet. An Animator takes one sync
        // script: the first.
        void ConnectRelay()
        {
            var relay = _animator.GetOrAddComponent<MovementAnimationRelayScript>();
            if (relay.TrySetSync(this))
                return;

            _warningLogger.LogWarning(
                $"Another {nameof(MovementAnimationSyncScript)} already drives Animator '{_animator.name}' - " +
                "this one won't hear when its pivots and landings start and end, or get its OnJumpLaunch events.");
        }

        // Rebuilt only when the settings change, so swapping between controllers that share them keeps the cache.
        void RefreshClipsSettings()
        {
            var settings = ResolveClipsSettings();
            if (_cachedClipsSettings != null && ReferenceEquals(settings, _resolvedClipsSettings))
                return;

            _resolvedClipsSettings = settings;
            _cachedClipsSettings = new CachedAnimationClipsSettings(settings, _warningLogger);
        }

        // Set in code, else the scene resolver's for the Animator's controller, else the reference clips' values.
        IAnimationClipsSettings ResolveClipsSettings()
        {
            if (_clipsSettingsOverride != null)
                return _clipsSettingsOverride;

            var controller = _animator.runtimeAnimatorController;
            var resolver = AnimationClipsSettingsResolverScript.Current;

            if (resolver.HasSome(out var current) && current.TryGetSettings(controller, out var settings) &&
                settings != null)
                return settings;

            WarnNoClipsSettings(controller, resolver);
            return DefaultAnimationClipsSettings.Instance;
        }

        // Once per controller.
        void WarnNoClipsSettings(
            RuntimeAnimatorController controller,
            Maybe<AnimationClipsSettingsResolverScript> resolver)
        {
            if (!_controllersWithoutClipsSettings.Add(controller))
                return;

            var controllerName = controller != null ? controller.name : "(none)";

            _warningLogger.LogWarning(!resolver.HasSome(out var current)
                ? $"No {nameof(AnimationClipsSettingsResolverScript)} in use - using the default clips settings for " +
                  $"Animator controller '{controllerName}'. Add one to a scene loaded with this character or before it."
                : $"'{current.name}' has no clips settings for Animator controller '{controllerName}' - using the " +
                  "defaults. Add an entry for it, or register it before the Animator is given it.");
        }

        // Skips a pivot or landing whose animation never starts (usually no transition for its ID, or no pivot or
        // landing behaviour), and cleans up what it set on the Animator.
        void Update()
        {
            // Turned off (e.g. ragdolled): nothing can play or finish a pivot or landing, and Unity resets the
            // Animator when it's turned on again. Complete them now rather than leave them to the timeouts.
            if (!_animator.isActiveAndEnabled)
            {
                CompleteAnimatorRequests();
                return;
            }

            CheckControllerChanged();

            var deltaTime = GetDeltaTime();

            if (_pendingPivotId.HasValue)
            {
                _pendingPivotTime += deltaTime;

                if (_pendingPivotTime > _animationStartTimeout)
                {
                    var pivotId = _pendingPivotId.Value;
                    AbandonPendingPivot();
                    WarnNotStarted(_unstartedPivotIds, pivotId, "Pivot", nameof(PivotStateMachineBehaviour));

                    _movementSourceManager?.CompletePivot();
                }
            }

            if (_pendingLandingId.HasValue)
            {
                _pendingLandingTime += deltaTime;

                if (_pendingLandingTime > _animationStartTimeout)
                {
                    var landingId = _pendingLandingId.Value;
                    AbandonPendingLanding();
                    WarnNotStarted(_unstartedLandingIds, landingId, "Landing", nameof(LandingStateMachineBehaviour));

                    _movementSourceManager?.CompleteLanding();
                }
            }
        }

        // MovementAnimationRelayScript's OnJumpLaunch: the animation event on a jump wind-up's clip. Not called
        // OnJumpLaunch here, as Unity calls an animation event's method on every component of the Animator's GameObject
        // that has one, whatever its access: with this on that GameObject too, the jump would be launched twice.
        internal void LaunchJump()
        {
            _isAwaitingJumpLaunch = false;
            _movementSourceManager?.TriggerJump();
        }

        // MovementAnimationRelayScript.OnDisable: the Animator's GameObject was deactivated. As when the Animator is
        // turned off (Update), but straight away, so it's noticed even when it's turned on again within the frame.
        internal void OnAnimatorDisabled()
        {
            CompleteAnimatorRequests();
            _plantedFoot.Reset();
        }

        // Given another controller, the Animator starts again from its default state with its parameters reset: a
        // pivot or landing can't start or finish, and a wind-up's Jump trigger is gone. Complete them, as when the
        // Animator is turned off, and take the new controller's clips settings. Also checked before each request, so
        // one made just after the swap isn't dropped, and in LateUpdate, so a swap after Update doesn't get a frame of
        // the old clips' speeds.
        void CheckControllerChanged()
        {
            if (_animator.runtimeAnimatorController == _controller)
                return;

            _controller = _animator.runtimeAnimatorController;
            _isStrafeLegsParameterKnown = false;
            CompleteAnimatorRequests();
            _plantedFoot.Reset();

            // Before Start, Start resolves them.
            if (_cachedClipsSettings != null)
                RefreshClipsSettings();
        }

        void LateUpdate()
        {
            if (!_animator.isActiveAndEnabled)
            {
                _plantedFoot.Reset();
                return;
            }

            CheckControllerChanged();

            if (_movementSourceManager == null)
                return;

            TrackPlantedFoot();
            ApplyJumpingAndFalling();

            // Relative to the animated body, not transform.root, which is a container if the character has a parent.
            var velocity = _animator.transform.InverseTransformDirection(_movementSourceManager.CurrentVelocity);
            velocity.y = 0;

            _animator.SetBool(AnimatorParameters.Strafing, _movementSourceManager.Strafe);

            // Both blend trees' parameters follow the movement whichever state is playing, so switching strafe on or
            // off starts the other state at the character's speed and direction, mid-stride, rather than from idle.
            _animator.SetFloat(AnimatorParameters.StrafeX, velocity.x, _dampeningTime, Time.deltaTime);
            _animator.SetFloat(AnimatorParameters.StrafeY, velocity.z, _dampeningTime, Time.deltaTime);

            _animator.SetFloat(
                AnimatorParameters.MoveSpeed,
                velocity.magnitude,
                _dampeningTime,
                Time.deltaTime);

            ApplyGaits();
        }

        // The blend trees blend on gaits (GaitMapping), from the damped speeds above, so they follow the same easing.
        void ApplyGaits()
        {
            var moveSpeed = _animator.GetFloat(AnimatorParameters.MoveSpeed.Id);
            _animator.SetFloat(
                AnimatorParameters.LocomotionGait, GaitMapping.LocomotionGait(moveSpeed, _cachedClipsSettings));
            _animator.SetFloat(
                AnimatorParameters.MoveAnimationSpeed,
                GaitMapping.LocomotionAnimationSpeed(moveSpeed, _cachedClipsSettings));

            // The same direction, with the length mapped from the strafing speed.
            var strafe = new Vector2(
                _animator.GetFloat(AnimatorParameters.StrafeX.Id),
                _animator.GetFloat(AnimatorParameters.StrafeY.Id));

            var strafeSpeed = strafe.magnitude;
            var strafeGait = strafeSpeed > 0f
                ? strafe * (GaitMapping.StrafeGait(strafeSpeed, _cachedClipsSettings) / strafeSpeed)
                : Vector2.zero;

            _animator.SetFloat(AnimatorParameters.StrafeGaitX, strafeGait.x);
            _animator.SetFloat(AnimatorParameters.StrafeGaitY, strafeGait.y);
            _animator.SetFloat(
                AnimatorParameters.StrafeAnimationSpeed,
                GaitMapping.StrafeAnimationSpeed(strafeSpeed, _cachedClipsSettings));

            // Straight to the legs for the direction while Strafing isn't playing, so switching strafe on starts with
            // them rather than cross-fading.
            _strafeLegs.Update(
                strafeGait,
                _cachedClipsSettings.StrafeBackwardLegsAngle,
                _cachedClipsSettings.StrafeForwardLegsAngle,
                _strafeLegsBlendTime,
                GetDeltaTime(),
                snap: !_movementSourceManager.Strafe);

            if (HasStrafeLegsParameter())
                _animator.SetFloat(AnimatorParameters.StrafeLegs, _strafeLegs.Blend);
        }

        // Read from the Animator once per controller, while it's on (its parameters are empty until then).
        bool HasStrafeLegsParameter()
        {
            if (_isStrafeLegsParameterKnown)
                return _hasStrafeLegsParameter;

            _hasStrafeLegsParameter = false;

            foreach (var parameter in _animator.parameters)
            {
                if (parameter.nameHash != AnimatorParameters.StrafeLegs.Id ||
                    parameter.type != AnimatorControllerParameterType.Float)
                    continue;

                _hasStrafeLegsParameter = true;
                break;
            }

            _isStrafeLegsParameterKnown = true;
            return _hasStrafeLegsParameter;
        }

        // After the Animator has posed the skeleton this frame, so a pivot or jump requested later can be played in
        // its version for the planted foot (RightFootPlanted).
        void TrackPlantedFoot()
        {
            if (_leftFoot != null && _rightFoot != null)
                _plantedFoot.Update(_leftFoot.position, _rightFoot.position, GetDeltaTime());
        }

        // Null when it isn't known (no foot bones, or the feet haven't moved yet): the main version plays.
        bool? RightFootPlanted =>
            _hasRightFootPlantedOverride ? _rightFootPlantedOverride : _plantedFoot.IsRightFootPlanted;

        float GetDeltaTime() =>
            _animator.updateMode == AnimatorUpdateMode.UnscaledTime
                ? Time.unscaledDeltaTime
                : Time.deltaTime;

        // Called by PivotStateMachineBehaviour.
        internal void OnPivotStarted()
        {
            // A second state inside the pivot's state machine is the same pivot.
            if (_pendingPivotId.HasValue)
                _playingPivotId = _pendingPivotId;

            _pendingPivotId = null;
            _isPivotPlaying = true;
        }

        // Called by PivotStateMachineBehaviour.
        internal void OnPivotEnded()
        {
            // Cancelled: the movement source has stopped waiting for it.
            if (!_isPivotPlaying)
                return;

            _isPivotPlaying = false;
            _pendingPivotId = null;
            _animator.SetBool(AnimatorParameters.Pivoting, false);

            // Root motion has already turned the character: the movement source measures the turn itself.
            _animator.applyRootMotion = false;

            _movementSourceManager?.CompletePivot();
        }

        // Called by LandingStateMachineBehaviour.
        internal void OnLandingStarted()
        {
            _pendingLandingId = null;
            _isLandingPlaying = true;
        }

        // Called by LandingStateMachineBehaviour.
        internal void OnLandingEnded()
        {
            // Cancelled: the movement source has stopped waiting for it.
            if (!_isLandingPlaying)
                return;

            _isLandingPlaying = false;
            _pendingLandingId = null;
            _animator.SetBool(AnimatorParameters.Landing, false);

            _movementSourceManager?.CompleteLanding();
        }

        void SubscribeToMovement()
        {
            if (_movementSourceManager == null)
                return;

            _movementSourceManager.JumpTriggerRequested += OnJumpTriggerRequested;
            _movementSourceManager.JumpBegan += OnJumpBegan;
            _movementSourceManager.JumpEnded += OnJumpEnded;
            _movementSourceManager.PivotRequested += OnPivotRequested;
            _movementSourceManager.FallBegan += OnFallBegan;
            _movementSourceManager.FallEnded += OnFallEnded;
            _movementSourceManager.LandingRequested += OnLandingRequested;
            _movementSourceManager.PivotCancelled += OnPivotCancelled;
            _movementSourceManager.LandingCancelled += OnLandingCancelled;
            _movementSourceManager.JumpTriggerCancelled += OnJumpTriggerCancelled;
            _movementSourceManager.ActiveSourceChanged += OnActiveSourceChanged;
        }

        void UnsubscribeFromMovement()
        {
            if (_movementSourceManager == null)
                return;

            _movementSourceManager.JumpTriggerRequested -= OnJumpTriggerRequested;
            _movementSourceManager.JumpBegan -= OnJumpBegan;
            _movementSourceManager.JumpEnded -= OnJumpEnded;
            _movementSourceManager.PivotRequested -= OnPivotRequested;
            _movementSourceManager.FallBegan -= OnFallBegan;
            _movementSourceManager.FallEnded -= OnFallEnded;
            _movementSourceManager.LandingRequested -= OnLandingRequested;
            _movementSourceManager.PivotCancelled -= OnPivotCancelled;
            _movementSourceManager.LandingCancelled -= OnLandingCancelled;
            _movementSourceManager.JumpTriggerCancelled -= OnJumpTriggerCancelled;
            _movementSourceManager.ActiveSourceChanged -= OnActiveSourceChanged;
        }

        // A jump profile matched: play its wind-up, in its version for the planted foot, which launches the jump from
        // an animation event (OnJumpLaunch).
        void OnJumpTriggerRequested(FootVariantId jump)
        {
            // An Animator that's off can't play the wind-up.
            if (!_animator.isActiveAndEnabled)
            {
                _movementSourceManager.TriggerJump();
                return;
            }

            CheckControllerChanged();

            _animator.SetInteger(AnimatorParameters.JumpId, jump.For(RightFootPlanted));
            _animator.SetTrigger(AnimatorParameters.Jump);
            _isAwaitingJumpLaunch = true;
        }

        void OnJumpBegan()
        {
            // Launched, by its wind-up or without it (e.g. the destination's timeout).
            _isAwaitingJumpLaunch = false;
            _isJumping = true;
            ApplyJumpingAndFalling();
        }

        void OnJumpEnded()
        {
            _isJumping = false;
            ApplyJumpingAndFalling();
        }

        void OnFallBegan()
        {
            _isFalling = true;
            ApplyJumpingAndFalling();
        }

        void OnFallEnded()
        {
            _isFalling = false;
            ApplyJumpingAndFalling();
        }

        // Played in its version for the planted foot, decided now: the Animator plays whichever ID it's given.
        void OnPivotRequested(FootVariantId pivot)
        {
            // An Animator that's off can't play the pivot, so complete it now, without turning.
            // The movement source then turns normally instead.
            if (!_animator.isActiveAndEnabled)
            {
                _movementSourceManager.CompletePivot();
                return;
            }

            CheckControllerChanged();

            var pivotId = pivot.For(RightFootPlanted);
            _animator.SetInteger(AnimatorParameters.PivotId, pivotId);

            _animator.applyRootMotion = true;

            // The controller plays a pivot while Pivoting is set: cleared once it's no longer wanted (ended,
            // cancelled, skipped or dropped), a pivot can't start late, and one playing stops straight away rather
            // than play its clip to the end.
            _animator.SetBool(AnimatorParameters.Pivoting, true);

            _pendingPivotId = pivotId;
            _pendingPivotTime = 0f;
        }

        void OnLandingRequested(int landingId)
        {
            // An Animator that's off can't play the landing, so complete it now.
            if (!_animator.isActiveAndEnabled)
            {
                _movementSourceManager.CompleteLanding();
                return;
            }

            CheckControllerChanged();

            _animator.SetInteger(AnimatorParameters.LandingId, landingId);

            // As Pivoting: the controller plays a landing while Landing is set, so once it's cleared (ended,
            // cancelled, skipped or dropped) a landing can't start late, and one playing stops straight away.
            _animator.SetBool(AnimatorParameters.Landing, true);

            _pendingLandingId = landingId;
            _pendingLandingTime = 0f;
        }

        // The movement source no longer wants the pivot (e.g. its trip was paused, or it timed out).
        // Undo what was set on the Animator for it, including root motion if the animation has started.
        void OnPivotCancelled()
        {
            AbandonPendingPivot();
            _isPivotPlaying = false;
        }

        void OnLandingCancelled()
        {
            _isLandingPlaying = false;
            AbandonPendingLanding();
        }

        // A deferred jump abandoned before its animation launched it.
        void OnJumpTriggerCancelled()
        {
            _isAwaitingJumpLaunch = false;
            _animator.ResetTrigger(AnimatorParameters.Jump.Id);
        }

        // Another movement source took over. The old one has dropped its waits, and won't end a jump or fall
        // it was in the middle of, so drop everything set on the Animator for it, as if it had cancelled
        // them: a pivot or landing (started or not), a deferred jump's trigger, and the Jumping and Falling
        // flags. The new source sets what it needs. A pivot or landing playing stops (Pivoting / Landing is
        // cleared).
        void OnActiveSourceChanged()
        {
            OnPivotCancelled();
            OnLandingCancelled();
            OnJumpTriggerCancelled();

            _isJumping = false;
            _isFalling = false;
            ApplyJumpingAndFalling();
        }

        // While the Animator is off there's nothing to set: Unity resets its parameters when it's turned on
        // again, and LateUpdate sets these again from then on.
        void ApplyJumpingAndFalling()
        {
            if (!_animator.isActiveAndEnabled)
                return;

            _animator.SetBool(AnimatorParameters.Jumping, _isJumping);
            _animator.SetBool(AnimatorParameters.Falling, _isFalling);
        }

        // The Animator was turned off or given another controller, or this GameObject deactivated. A pivot or landing
        // that was waiting to start, or playing, will never finish, so complete it now (a pivot without turning), and
        // launch a jump whose wind-up was waiting. Unity resets the Animator's parameters when it's turned on again
        // or given another controller, so only root motion needs undoing.
        void CompleteAnimatorRequests()
        {
            if (_pendingPivotId.HasValue || _isPivotPlaying)
            {
                _pendingPivotId = null;
                _isPivotPlaying = false;

                if (_animator != null)
                    _animator.applyRootMotion = false;

                if (_movementSourceManager != null)
                    _movementSourceManager.CompletePivot();
            }

            if (_pendingLandingId.HasValue || _isLandingPlaying)
            {
                _pendingLandingId = null;
                _isLandingPlaying = false;

                if (_movementSourceManager != null)
                    _movementSourceManager.CompleteLanding();
            }

            // Nothing will play the wind-up, so launch the jump now rather than leave it to the movement source's
            // timeout, which cancels it.
            if (_isAwaitingJumpLaunch)
            {
                _isAwaitingJumpLaunch = false;

                if (_movementSourceManager != null)
                    _movementSourceManager.TriggerJump();
            }
        }

        // Only undoes what was set for a pivot: with none requested or playing, root motion is someone else's
        // (an emote or attack playing root motion) and is left as it is.
        void AbandonPendingPivot()
        {
            if (!_pendingPivotId.HasValue && !_isPivotPlaying)
                return;

            _pendingPivotId = null;
            _animator.SetBool(AnimatorParameters.Pivoting, false);
            _animator.applyRootMotion = false;
        }

        void AbandonPendingLanding()
        {
            _pendingLandingId = null;
            _animator.SetBool(AnimatorParameters.Landing, false);
        }

        void WarnNotStarted(HashSet<int> unstartedIds, int id, string kind, string behaviourName)
        {
            if (!unstartedIds.Add(id))
                return;

            _warningLogger.LogWarning(
                $"{kind} ID {id} didn't start within {_animationStartTimeout} s - skipping it. " +
                $"Check the Animator controller has a {behaviourName} and a transition for {kind} ID {id}.");
        }
    }
}
