using Strawhenge.Navigation.Unity.Animation;
using Strawhenge.Navigation.Unity.Facing;
using Strawhenge.Navigation.Unity.Locomotion.Motors;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using Strawhenge.Navigation.Unity.Maneuvers;
using Strawhenge.Navigation.Unity.Maneuvers.Jumps;
using Strawhenge.Navigation.Unity.Maneuvers.Pivots;
using Strawhenge.Navigation.Unity.Maneuvers.Landings;
using System;
using System.Collections.Generic;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Locomotion
{
    // Direct-control locomotion: speeds, turning, pivots, jumps, coyote time, falls and landings. Knows nothing
    // about how the character is moved; ICharacterMotor does that. LocomotionScript wires it up, steps it and
    // turns it on and off; consumers make their requests here (LocomotionScript.LocomotionController).
    //
    // Each step is two halves either side of the motor's move:
    // BeginStep reads the motor (grounded, position, rotation) and works out the move; EndStep reacts to the
    // result. Pull motors are driven by Step; externally stepped motors call the halves from their callbacks,
    // through ILocomotionStepper.
    public sealed class LocomotionController : ILocomotionStepper
    {
        readonly ICharacterMotor _motor;
        readonly float _animatorWaitTimeout;
        readonly ILogger _logger;

        ILocomotionSettings _settings;
        bool _isActive;
        bool _isAwaitingEndStep;
        bool _isGrounded;
        bool _wasGrounded;
        Vector3 _velocity;

        Vector3 _input;

        float _horizontalSpeed;
        float _verticalSpeed;

        // The horizontal velocity asked for in the last step that moved. In the air it's the velocity itself:
        // steered towards the input, or held.
        Vector3 _momentum;

        bool _isAwaitingJumpTrigger;
        bool _jump;
        bool _isJumping;

        Quaternion _targetRotation;

        bool _isFalling;
        float _timeSinceGrounded;
        float _fallDistance;
        // The height falls and landings count from: where the character last stood, raised while it's off the ground
        // and not jumping to the highest it has been since (lifted, knocked up, teleported), and reset to where it
        // is when locomotion is turned on. A jump's counts from its take-off height.
        float _groundedY;
        float _landingDrop;
        bool _isLanding;

        float _turnAngle;
        bool _isPivoting;
        Quaternion _pivotStartRotation;
        bool _suppressPivotsUntilTurned;

        // From standing, towards a direction a stationary or start pivot covers, the character holds still for
        // StationaryPivotDecisionTime to see whether the input is a tap or a hold: released, the stationary pivot
        // (turn on the spot) plays; still held, the start pivot (turn and move off), or with none, it turns and
        // moves off normally. Held still, the turn is measured from the facing it started with, however a stick
        // ramps up or wavers on its way.
        bool _isDecidingStationaryPivot;
        float _stationaryPivotDecisionTime;
        float _stationaryPivotDecisionSpeed;

        // The last direction given, kept through a release, and whether one was given since the last step, so a
        // tap given and released between two steps still counts.
        Vector3 _lastInputDirection;
        bool _hadInputSinceLastStep;

        // A hold has been decided: no other decision starts until the input is released, or the character, turning
        // and speeding up from standing, would be held still again on the next step.
        bool _isStationaryPivotDecisionSpent;

        // Where a sharp turn began: the facing and speed before it slowed the character. A stick sweeps through
        // the angles in between on its way round, limiting the speed and turning the character as it goes, so
        // moving pivots match on these rather than on where the sweep has got to.
        bool _isSharpTurning;
        Quaternion _sharpTurnStartRotation;
        float _sharpTurnStartSpeed;

        // Ending strafe while moving leaves the character facing away from where it travels (running backwards, say).
        // Turning to face that way again isn't a change of direction, so no pivot plays and the speed isn't limited
        // for a sharp turn, until it faces within SharpTurnAngle of the input, the input stops, or the input turns
        // SharpTurnAngle or more away from the direction it was travelling in when strafe ended (a real change of
        // direction, which the usual rules handle).
        bool _wasStrafing;
        bool _isRealigningAfterStrafe;
        Vector3 _strafeEndTravelDirection;

        FootVariantId _pivotId;
        float _pivotWaitTime;
        int _landingId;
        float _landingWaitTime;
        float _jumpTriggerWaitTime;
        readonly HashSet<int> _timedOutPivotIds = new();
        readonly HashSet<int> _timedOutLandingIds = new();
        readonly HashSet<int> _timedOutJumpIds = new();

        // The jump profile whose wind-up is awaited (while _isAwaitingJumpTrigger).
        FootVariantId _jumpId;

        // IsAirborne as last reported by IsAirborneChanged.
        bool _wasAirborne;

        // LocomotionHold handles held (see Hold), and how many of them turned gravity off.
        int _holdCount;
        int _gravityOffHoldCount;

        // Standing still and not strafing, turning to face FacingTarget (see TryHandleFacingTurn), and how long the
        // target has been past FacingTurnStartAngle before that.
        bool _isFacingTurn;
        float _facingTurnDelayTime;

        // See SetManeuversDisabled.
        bool _maneuversDisabled;

        // settings: pass a CachedLocomotionSettings; the profile arrays are read every step.
        internal LocomotionController(
            ICharacterMotor motor,
            ILocomotionSettings settings,
            float animatorWaitTimeout,
            ILogger logger)
        {
            _motor = motor;
            _settings = settings;
            _animatorWaitTimeout = animatorWaitTimeout;
            _logger = logger;
        }

        // A jump profile matched: its wind-up animation should play, and launch the jump (TriggerJump).
        internal event Action<FootVariantId> JumpTriggerRequested;

        // A requested jump wind-up timed out, or the character was warped or held or had its maneuvers disabled, and
        // the jump was cancelled, so nothing should launch it.
        internal event Action JumpTriggerCancelled;

        public event Action JumpBegan;

        public event Action JumpEnded;

        internal event Action<FootVariantId> PivotRequested;

        // A requested pivot was given up before it was completed, as it carried the character off the ground (its
        // root motion over a ledge) or the character was warped or held or had its maneuvers disabled, so whatever
        // plays it should drop it.
        internal event Action PivotCancelled;

        public event Action FallBegan;

        public event Action FallEnded;

        internal event Action<int> LandingRequested;

        // A requested landing was given up before it was completed, as the character was warped or held or had its
        // maneuvers disabled, so whatever plays it should drop it. Landings that time out are completed instead.
        internal event Action LandingCancelled;

        // IsHeld changed.
        public event Action<bool> HeldChanged;

        // Follows LocomotionScript being enabled and disabled.
        public event Action<bool> IsActiveChanged;

        // IsAirborne changed. Raised after a whole step (or a warp), never part-way through one, so a handler can
        // turn locomotion off. Not raised by turning locomotion on or off: read IsAirborne then.
        public event Action<bool> IsAirborneChanged;

        public bool IsActive => _isActive;

        // A LocomotionHold is held (see Hold).
        public bool IsHeld => _holdCount > 0;

        // How many holds are held, for the inspector (a hold that's never released keeps locomotion held).
        internal int HoldCount => _holdCount;

        // The velocity of the last step that moved, kept through steps that don't (a pivot playing): Pivoting and
        // the animation sync expect the velocity coming in. Kept here so motors only report their last move.
        public Vector3 CurrentVelocity => _velocity;

        // How far the character has dropped: below the last ground it stood on (raised while it's off the ground
        // and not jumping, if it's lifted higher), or below its take-off height during a jump, so an ordinary jump
        // on flat ground stays at 0. 0 while grounded, and while locomotion is off. Updated each step; for a
        // consumer's own reactions to long falls (a ragdoll, say).
        public float CurrentFallDistance => _isActive ? _fallDistance : 0f;

        // A point to face (FacingScript sets it on both controllers), read every step. While strafing, the
        // character turns to face it rather than holding its facing. Standing still and not strafing, it turns to
        // face it once it's FacingTurnStartAngle off (after FacingTurnDelay), playing a stationary pivot if one
        // matches, until it's within FacingTurnStopAngle. Ignored while moving and not strafing, and while
        // airborne except when strafing with AllowAirborneRotation. FacingTarget.None for none.
        internal FacingTarget FacingTarget { get; set; } = FacingTarget.None;

        public bool Walk { get; set; }

        public bool Sprint { get; set; }

        public bool Strafe { get; set; }

        // Jumping, or falling once the character has dropped FallDistance, while locomotion is on. Not just off the
        // ground: stepping down stairs or a small bump, and coyote time, are still on the ground as far as control
        // goes. LocomotionToggleScript holds Destination paused while it's true, so a trip resumes once landed.
        public bool IsAirborne => _isActive && (_isJumping || _isFalling);

        // Whether the motor finds ground under the character right now: as of its last move, or by a check of its own
        // once something else has moved the character (a held action's root motion). Unlike IsAirborne, it turns
        // false as soon as the character leaves the ground, and it still tells while held without gravity, when the
        // character doesn't fall (landing an action off a ledge, say). False while locomotion is off.
        public bool IsGrounded => _isActive && _motor.IsGrounded;

        // The same threshold GetVelocity has always used for following the input rather than the facing.
        bool HasMoveInput => _input.sqrMagnitude > 0.01f;

        // In the air, whether _momentum is held rather than steered: always with Momentum, and while there's no
        // input with ControlledKeepsMomentum.
        bool HoldsMomentum =>
            _settings.AirborneMovement == AirborneMovement.Momentum ||
            (_settings.AirborneMovement == AirborneMovement.ControlledKeepsMomentum && !HasMoveInput);

        internal void SetSettings(ILocomotionSettings settings) => _settings = settings;

        internal void Activate()
        {
            _isActive = true;
            _wasGrounded = false;
            _velocity = Vector3.zero;
            _momentum = Vector3.zero;

            // Keep facing the way the character does until there's input. Otherwise it would turn to the input
            // from before it was deactivated (something else may have turned it since), or, before any input,
            // towards an all-zero quaternion.
            _targetRotation = _motor.Rotation;

            _motor.SetActive(true);

            // Something else may have moved the character while locomotion was off: a fall counts from here.
            _groundedY = _motor.Position.y;
            _fallDistance = 0f;
            _wasAirborne = IsAirborne;

            IsActiveChanged?.Invoke(true);
        }

        // While inactive, MovementSourceManagerScript routes the Animator's completion calls
        // (CompletePivot, CompleteLanding, TriggerJump) to another movement source, so anything
        // still waiting on them would block this controller forever once it is activated again.
        internal void Deactivate()
        {
            CancelAnimatorWaits();

            _isActive = false;
            _isAwaitingEndStep = false;
            _velocity = Vector3.zero;
            _momentum = Vector3.zero;
            _fallDistance = 0f;
            _wasAirborne = false;
            ResetFacingTurn();
            _motor.SetActive(false);
            IsActiveChanged?.Invoke(false);
        }

        // Puts the character somewhere else straight away (loading a save, placing a character), whether locomotion
        // is on or off. Whatever it was doing ends: its speeds and momentum are dropped, a jump or fall in progress
        // ends without a landing (JumpEnded / FallEnded, so they stay paired), and a pivot, landing or jump wind-up
        // being waited for is cancelled (PivotCancelled / LandingCancelled / JumpTriggerCancelled), so whatever
        // plays it drops it. Falls count from the new height, and there's no coyote time until it has stood on the
        // ground again. It faces rotation when given, else keeps its facing.
        internal void Warp(Vector3 position, Quaternion? rotation = null)
        {
            var wasPivoting = _isPivoting;
            var wasLanding = _isLanding;
            var wasAwaitingJumpTrigger = _isAwaitingJumpTrigger;
            var wasJumping = _isJumping;
            var wasFalling = _isFalling;

            CancelAnimatorWaits();

            _isJumping = false;
            _isFalling = false;
            _horizontalSpeed = 0f;
            _verticalSpeed = 0f;
            _velocity = Vector3.zero;
            _momentum = Vector3.zero;
            _wasGrounded = false;
            _timeSinceGrounded = float.PositiveInfinity;
            _groundedY = position.y;
            _fallDistance = 0f;
            _landingDrop = 0f;
            _targetRotation = rotation ?? _motor.Rotation;
            ResetFacingTurn();

            _motor.Warp(position, _targetRotation);

            // Raised last, so a handler finds the character already warped.
            if (wasPivoting)
                PivotCancelled?.Invoke();

            if (wasLanding)
                LandingCancelled?.Invoke();

            if (wasAwaitingJumpTrigger)
                JumpTriggerCancelled?.Invoke();

            if (wasJumping)
                JumpEnded?.Invoke();

            if (wasFalling)
                FallEnded?.Invoke();

            NotifyIsAirborneChanged();
        }

        // Holds locomotion until the handle is released, and any other holds too: something else moves and turns
        // the character meanwhile (an emote or attack, say), and locomotion stays on (its motor too, so the
        // character still collides) but doesn't move it sideways or turn it, and ignores input, jumps and facing.
        // With gravity it still moves it down: falls raise FallBegan / FallEnded, but request no landings. Several
        // systems can each hold it. The first hold cancels anything waiting on the Animator (PivotCancelled /
        // LandingCancelled / JumpTriggerCancelled), and CurrentVelocity reads zero. With useGravity false (any hold
        // can turn gravity off) whatever moves the character owns its height too, so a jump or fall in progress
        // ends (JumpEnded / FallEnded) and nothing moves it down. Once the last hold is released, locomotion carries
        // on from wherever the character is, and falls count from there. Holds outlast turning locomotion off.
        //
        // Release every handle taken, including when the holder is disabled or destroyed: one that's never
        // released keeps locomotion held (the LocomotionScript inspector shows how many are held).
        public LocomotionHold Hold(bool useGravity = true)
        {
            var hold = new LocomotionHold(this, useGravity);
            var wasHeld = IsHeld;
            var hadGravity = _gravityOffHoldCount == 0;

            _holdCount++;
            if (!useGravity)
                _gravityOffHoldCount++;

            var wasPivoting = false;
            var wasLanding = false;
            var wasAwaitingJumpTrigger = false;
            var wasJumping = false;
            var wasFalling = false;

            if (!wasHeld)
            {
                wasPivoting = _isPivoting;
                wasLanding = _isLanding;
                wasAwaitingJumpTrigger = _isAwaitingJumpTrigger;

                CancelAnimatorWaits();
                ResetFacingTurn();

                _horizontalSpeed = 0f;
                _velocity = Vector3.zero;
                _momentum = Vector3.zero;
            }

            if (hadGravity && !useGravity)
            {
                wasJumping = _isJumping;
                wasFalling = _isFalling;

                _isJumping = false;
                _isFalling = false;
                _verticalSpeed = 0f;
            }

            // Raised last, so a handler finds locomotion already held.
            if (wasPivoting)
                PivotCancelled?.Invoke();

            if (wasLanding)
                LandingCancelled?.Invoke();

            if (wasAwaitingJumpTrigger)
                JumpTriggerCancelled?.Invoke();

            if (wasJumping)
                JumpEnded?.Invoke();

            if (wasFalling)
                FallEnded?.Invoke();

            if (!wasHeld)
                HeldChanged?.Invoke(true);

            NotifyIsAirborneChanged();
            return hold;
        }

        // While disabled (MovementRestrictions.DisableManeuvers) the character moves, turns, strafes and falls as
        // usual, but doesn't pivot, jump or play landings. Disabling cancels a pivot, landing or jump wind-up being
        // waited for (PivotCancelled / LandingCancelled / JumpTriggerCancelled); a jump already in the air carries
        // on. Outlasts turning locomotion off.
        internal void SetManeuversDisabled(bool disabled)
        {
            if (_maneuversDisabled == disabled)
                return;

            _maneuversDisabled = disabled;

            if (!disabled)
            {
                // Part-way through a turn, finish it normally rather than start a pivot for what's left of it.
                _suppressPivotsUntilTurned |= IsInAnyPivotAngleRange();
                return;
            }

            var wasPivoting = _isPivoting;
            var wasLanding = _isLanding;
            var wasAwaitingJumpTrigger = _isAwaitingJumpTrigger;

            _isPivoting = false;
            _isDecidingStationaryPivot = false;
            _isSharpTurning = false;
            _isLanding = false;
            _isAwaitingJumpTrigger = false;
            _jump = false;

            // Raised last, so a handler finds maneuvers already disabled.
            if (wasPivoting)
                PivotCancelled?.Invoke();

            if (wasLanding)
                LandingCancelled?.Invoke();

            if (wasAwaitingJumpTrigger)
                JumpTriggerCancelled?.Invoke();
        }

        internal void Release(LocomotionHold hold)
        {
            _holdCount--;
            if (!hold.UseGravity)
                _gravityOffHoldCount--;

            if (IsHeld)
                return;

            // Whatever moved the character may have taken it anywhere: carry on from there.
            _groundedY = _motor.Position.y;
            _fallDistance = 0f;
            _wasGrounded = false;
            _targetRotation = _motor.Rotation;

            HeldChanged?.Invoke(false);
        }

        internal void Step(float deltaTime)
        {
            var step = BeginStep(deltaTime);

            if (step.ShouldMove)
                EndStep(_motor.Move(step, deltaTime));

            NotifyIsAirborneChanged();
        }

        // Explicit, so the stepping only shows to the motors given the stepper, not on the controller's API.
        LocomotionStep ILocomotionStepper.BeginStep(float deltaTime) => BeginStep(deltaTime);

        void ILocomotionStepper.EndStep(MotorMoveResult result)
        {
            EndStep(result);
            NotifyIsAirborneChanged();
        }

        void NotifyIsAirborneChanged()
        {
            var isAirborne = IsAirborne;

            if (isAirborne == _wasAirborne)
                return;

            _wasAirborne = isAirborne;
            IsAirborneChanged?.Invoke(isAirborne);
        }

        // When ShouldMove is false (inactive, or a pivot is playing), the motor must leave the character
        // where it is and keep Rotation; CurrentVelocity keeps the last move's velocity. EndStep isn't needed.
        LocomotionStep BeginStep(float deltaTime)
        {
            if (!_isActive)
                return LocomotionStep.Stationary(_motor.Rotation);

            // Read once, so every part of the step sees the same value (and a motor that works it out on
            // demand does that once).
            _isGrounded = _motor.IsGrounded;

            // Something else moves the character (see Hold).
            if (IsHeld)
                return BeginHeldStep(deltaTime);

            HandleAnimatorWaitTimeouts(deltaTime);
            HandleFalling(deltaTime);
            CancelPivotOffTheGround();

            var rotation = HandleRotation(deltaTime);

            if (_isPivoting)
                return LocomotionStep.Stationary(rotation);

            // Read before CalculateVerticalSpeed starts or ends a jump, so the whole step is either in the air
            // or on the ground.
            var isAirborne = IsAirborne;

            CalculateHorizontalSpeed(deltaTime, isAirborne);
            var jumpStarted = CalculateVerticalSpeed(deltaTime);

            _isAwaitingEndStep = true;
            return LocomotionStep.Moving(GetVelocity(rotation, isAirborne), rotation, jumpStarted);
        }

        // Held (see Hold): something else moves and turns the character. With gravity, locomotion still moves it
        // down: falls raise FallBegan / FallEnded, but no landings are requested (Land). Without, it doesn't move
        // it at all. Either way the motor is told (LocomotionStep.IsHeld), every step.
        LocomotionStep BeginHeldStep(float deltaTime)
        {
            var useGravity = _gravityOffHoldCount == 0;

            if (useGravity)
            {
                HandleFalling(deltaTime);
                CalculateVerticalSpeed(deltaTime);
            }

            _isAwaitingEndStep = true;
            return LocomotionStep.Held(_verticalSpeed, _motor.Rotation, useGravity);
        }

        void EndStep(MotorMoveResult result)
        {
            if (!_isAwaitingEndStep) return;
            _isAwaitingEndStep = false;

            // Held, whatever moves the character owns its velocity: the animation sync sees none.
            _velocity = IsHeld ? Vector3.zero : _motor.Velocity;
            ManageCollisions(result);
        }

        public void Move(Vector3 input)
        {
            input.y = 0;

            if (input.sqrMagnitude > 1f)
                input.Normalize();

            if (input.sqrMagnitude > 0.001f)
                _targetRotation = Quaternion.LookRotation(input);

            // HasMoveInput's threshold.
            if (input.sqrMagnitude > 0.01f)
            {
                _lastInputDirection = input.normalized;
                _hadInputSinceLastStep = true;
            }

            _input = input;
        }

        // With a matching jump profile, waits for its wind-up animation to launch the jump (TriggerJump);
        // otherwise jumps straight away. The profile is matched once, here: pressing again during the wind-up
        // does nothing. Ignored while inactive: nothing would launch it, so it would be left waiting, holding the
        // character still, once activated again. Ignored while maneuvers are disabled too.
        public void Jump()
        {
            if (!_isActive || IsHeld || _maneuversDisabled ||
                _isJumping || _isPivoting || _isLanding || _isAwaitingJumpTrigger ||
                _timeSinceGrounded > _settings.CoyoteTime)
                return;

            // Jumping isn't a turn on the spot: the character jumps, and turns normally.
            _isDecidingStationaryPivot = false;

            _isAwaitingJumpTrigger = true;
            _jumpTriggerWaitTime = 0f;

            if (TryMatchJump(out var jumpId))
            {
                _jumpId = jumpId;
                JumpTriggerRequested?.Invoke(jumpId);
            }
            else
            {
                TriggerJump();
            }
        }

        internal void TriggerJump()
        {
            if (!_isAwaitingJumpTrigger) return;
            _isAwaitingJumpTrigger = false;

            _jump = true;
        }

        // Matched on the speed and, while strafing, the direction of movement relative to the facing. A wind-up
        // only plays from the ground: already off it (coyote time), the character jumps straight away.
        bool TryMatchJump(out FootVariantId jumpId)
        {
            if (_timeSinceGrounded > 0f)
            {
                jumpId = default;
                return false;
            }

            return JumpMatching.TryMatch(
                _settings.Jumps,
                _settings.StrafeJumps,
                Strafe,
                _horizontalSpeed,
                JumpMatching.GetDirection(_motor.Rotation, _momentum),
                out jumpId);
        }

        // Root motion has turned the character while the pivot played, so there's nothing left to apply.
        internal void CompletePivot()
        {
            if (!_isPivoting) return;

            _isPivoting = false;

            // A pivot that didn't turn the character (no animation played it, e.g. no
            // PivotStateMachineBehaviour, or a clip without root rotation) would match again next step
            // and stop the character ever turning. Turn normally until out of every pivot's angle range.
            if (!PivotTurn.DidTurn(_pivotStartRotation, _motor.Rotation))
                _suppressPivotsUntilTurned = true;
        }

        // A pivot holds the character still, so nothing would let it fall: one whose root motion has carried it off
        // the ground (over a ledge) is given up, and the character falls straight away. It isn't airborne until it
        // has dropped FallDistance, so pivots wait until it has turned out of their angle ranges, as after a pivot
        // that didn't turn it; otherwise the same pivot would match again on the next step.
        void CancelPivotOffTheGround()
        {
            if (!_isPivoting || _isGrounded)
                return;

            _isPivoting = false;
            _suppressPivotsUntilTurned = true;
            PivotCancelled?.Invoke();
        }

        internal void CompleteLanding()
        {
            if (!_isLanding) return;
            _isLanding = false;
        }

        void CancelAnimatorWaits()
        {
            _isPivoting = false;
            _isDecidingStationaryPivot = false;
            _hadInputSinceLastStep = false;
            _isStationaryPivotDecisionSpent = false;
            _suppressPivotsUntilTurned = false;
            _isSharpTurning = false;
            _isRealigningAfterStrafe = false;

            _isLanding = false;

            _isAwaitingJumpTrigger = false;
            _jump = false;
        }

        // Safety net for waits nobody completes: no MovementAnimationSyncScript, nothing wired up, or an
        // animation that never finishes. MovementAnimationSyncScript gives up much sooner on an animation that
        // never starts; this covers everything else.
        void HandleAnimatorWaitTimeouts(float deltaTime)
        {
            if (_isPivoting)
            {
                _pivotWaitTime += deltaTime;

                if (_pivotWaitTime > _animatorWaitTimeout)
                {
                    WarnTimedOut(_timedOutPivotIds, _pivotId.Id, "Pivot", _pivotId.ToString());
                    CompletePivot();
                }
            }

            if (_isLanding)
            {
                _landingWaitTime += deltaTime;

                if (_landingWaitTime > _animatorWaitTimeout)
                {
                    WarnTimedOut(_timedOutLandingIds, _landingId, "Landing", _landingId.ToString());
                    CompleteLanding();
                }
            }

            if (_isAwaitingJumpTrigger)
            {
                _jumpTriggerWaitTime += deltaTime;

                if (_jumpTriggerWaitTime > _animatorWaitTimeout)
                {
                    if (_timedOutJumpIds.Add(_jumpId.Id))
                    {
                        _logger.LogWarning(
                            $"Jump ID {_jumpId} wasn't launched within {_animatorWaitTimeout} s - cancelling it. " +
                            "Check the jump animation has an " +
                            $"{nameof(MovementAnimationRelayScript.OnJumpLaunch)} event.");
                    }

                    // Cancelled rather than launched: a jump this long after the button press would be unexpected.
                    _isAwaitingJumpTrigger = false;
                    JumpTriggerCancelled?.Invoke();
                }
            }
        }

        // Once per ID (a pivot's main ID, for both its versions). description names the ID in the warning.
        void WarnTimedOut(HashSet<int> timedOutIds, int id, string kind, string description)
        {
            if (!timedOutIds.Add(id))
                return;

            _logger.LogWarning(
                $"{kind} ID {description} wasn't completed within {_animatorWaitTimeout} s - carrying on without it. " +
                $"Check a {nameof(MovementAnimationSyncScript)} is set up and the Animator has a transition for it.");
        }

        // Returns the rotation for this step. Unchanged while pivoting or landing, or when a pivot starts.
        Quaternion HandleRotation(float deltaTime)
        {
            var rotation = _motor.Rotation;

            var hadInput = _hadInputSinceLastStep;
            _hadInputSinceLastStep = false;

            if (!hadInput && !HasMoveInput)
                _isStationaryPivotDecisionSpent = false;

            if (_isPivoting || _isLanding) return rotation;

            var isAirborne = IsAirborne;
            if (isAirborne)
            {
                // Pivots are turns on the ground, so none in the air, and a stationary pivot being decided is dropped.
                _isDecidingStationaryPivot = false;
                _isSharpTurning = false;

                if (!_settings.AllowAirborneRotation)
                {
                    // Not turning, so the speed isn't limited for a sharp turn. _targetRotation keeps following
                    // the input, so the character turns to it once it lands.
                    _turnAngle = 0;
                    return rotation;
                }
            }

            if (Strafe)
            {
                _wasStrafing = true;
                _isRealigningAfterStrafe = false;
                _turnAngle = 0;
                _isSharpTurning = false;
                _isDecidingStationaryPivot = false;
                ResetFacingTurn();

                if (!TryGetFacingDirection(out var facing))
                {
                    _targetRotation = rotation;
                    return rotation;
                }

                _targetRotation = Quaternion.LookRotation(facing);
                return Quaternion.RotateTowards(rotation, _targetRotation, _settings.TurnSpeed * deltaTime);
            }

            if (_wasStrafing)
            {
                _wasStrafing = false;

                // Strafing held _targetRotation at the facing, and Move may not be called again to set it.
                if (HasMoveInput)
                    _targetRotation = Quaternion.LookRotation(_input);

                BeginRealigningAfterStrafe();
            }

            if (isAirborne)
                ResetFacingTurn();
            else if (TryHandleFacingTurn(rotation, hadInput, deltaTime, out var facingRotation))
                return facingRotation;

            _turnAngle = Vector3.SignedAngle(
                rotation * Vector3.forward,
                _input.normalized,
                Vector3.up
            );

            UpdateRealigningAfterStrafe();

            if (!_isRealigningAfterStrafe)
            {
                TrackSharpTurn(rotation, isAirborne);

                // No pivots in the air (see above): the character turns normally.
                if (!isAirborne && HandlePivots(rotation, hadInput, deltaTime))
                    return rotation;
            }

            return Quaternion.RotateTowards(
                rotation,
                _targetRotation,
                _settings.TurnSpeed * deltaTime);
        }

        // See _isRealigningAfterStrafe. Only while moving: from standing there's no direction of travel to keep.
        void BeginRealigningAfterStrafe()
        {
            var travel = Vector3.ProjectOnPlane(_velocity, Vector3.up);
            if (!HasMoveInput || travel.sqrMagnitude < 0.0001f)
                return;

            _isRealigningAfterStrafe = true;
            _strafeEndTravelDirection = travel.normalized;
        }

        // Called once _turnAngle is worked out for the step.
        void UpdateRealigningAfterStrafe()
        {
            if (!_isRealigningAfterStrafe)
                return;

            if (!HasMoveInput ||
                Mathf.Abs(_turnAngle) < _settings.SharpTurnAngle ||
                Vector3.Angle(_strafeEndTravelDirection, _input) >= _settings.SharpTurnAngle)
                _isRealigningAfterStrafe = false;
        }

        // Standing still and not strafing, with a facing target: once it's FacingTurnStartAngle off for
        // FacingTurnDelay, the character turns to face it, starting with a stationary pivot if one matches the angle
        // (no tap-or-hold decision: there's no input), until it's within FacingTurnStopAngle, where it stops. Returns
        // true with the step's rotation while turning; false leaves the step to the usual turning (input, moving,
        // deciding a stationary pivot, no target, or not turning to it).
        bool TryHandleFacingTurn(Quaternion rotation, bool hadInput, float deltaTime, out Quaternion result)
        {
            result = rotation;

            if (hadInput || HasMoveInput || _isDecidingStationaryPivot ||
                _horizontalSpeed >= _settings.StationaryPivotMaxSpeed ||
                !TryGetFacingDirection(out var facing))
            {
                ResetFacingTurn();
                return false;
            }

            var angle = Vector3.SignedAngle(rotation * Vector3.forward, facing, Vector3.up);

            if (!_isFacingTurn)
            {
                if (Mathf.Abs(angle) <= _settings.FacingTurnStartAngle)
                {
                    _facingTurnDelayTime = 0f;
                    return false;
                }

                _facingTurnDelayTime += deltaTime;
                if (_facingTurnDelayTime < _settings.FacingTurnDelay)
                    return false;

                // A pivot is only tried as the turn starts: one that didn't turn the character (no animation
                // played it) doesn't play again; the turn carries on without it.
                _isFacingTurn = true;
                _turnAngle = 0;
                _isSharpTurning = false;

                if (!_maneuversDisabled && !_suppressPivotsUntilTurned &&
                    TryPivot(_settings.StationaryPivots, _horizontalSpeed, angle))
                    return true;
            }

            if (Mathf.Abs(angle) <= _settings.FacingTurnStopAngle)
            {
                ResetFacingTurn();
                _targetRotation = rotation;
                return true;
            }

            _targetRotation = Quaternion.LookRotation(facing);
            result = Quaternion.RotateTowards(rotation, _targetRotation, _settings.TurnSpeed * deltaTime);
            return true;
        }

        bool TryGetFacingDirection(out Vector3 direction) =>
            FacingTarget.TryGetDirection(_motor.Position, out direction);

        void ResetFacingTurn()
        {
            _isFacingTurn = false;
            _facingTurnDelayTime = 0f;
        }

        // Decides a stationary pivot, or starts a moving one. Returns true when the rotation is held this step:
        // a pivot started, or a stationary pivot is being decided.
        bool HandlePivots(Quaternion rotation, bool hadInput, float deltaTime)
        {
            if (_maneuversDisabled)
                return false;

            if (_suppressPivotsUntilTurned)
            {
                _isDecidingStationaryPivot = false;

                if (!IsInAnyPivotAngleRange())
                    _suppressPivotsUntilTurned = false;

                return false;
            }

            if (_isDecidingStationaryPivot)
                return DecideStationaryPivot(rotation, deltaTime);

            if (TryBeginStationaryPivotDecision(rotation, hadInput))
                return DecideStationaryPivot(rotation, 0f);

            if (CheckForMovingPivots(out var movingPivot) && movingPivot.Id is FootVariantId movingPivotId)
            {
                Pivot(movingPivotId);
                return true;
            }

            return false;
        }

        // From standing (below StationaryPivotMaxSpeed), when the input given since the last step points where a
        // stationary or start pivot could play.
        bool TryBeginStationaryPivotDecision(Quaternion rotation, bool hadInput)
        {
            if (_isStationaryPivotDecisionSpent || !hadInput ||
                _horizontalSpeed >= _settings.StationaryPivotMaxSpeed)
                return false;

            var turnAngle = GetStationaryTurnAngle(rotation);

            if (!AnyPivotMatches(_settings.StationaryPivots, _horizontalSpeed, turnAngle) &&
                !AnyPivotMatches(_settings.StartPivots, _horizontalSpeed, turnAngle))
                return false;

            _isDecidingStationaryPivot = true;
            _stationaryPivotDecisionTime = 0f;
            _stationaryPivotDecisionSpeed = _horizontalSpeed;
            return true;
        }

        // Released: the stationary pivot for the last direction given. Held past StationaryPivotDecisionTime: the
        // start pivot for it. With no match either way, the decision ends and the character turns normally (returns
        // false); otherwise it holds still (returns true).
        bool DecideStationaryPivot(Quaternion rotation, float deltaTime)
        {
            var turnAngle = GetStationaryTurnAngle(rotation);

            if (!HasMoveInput)
            {
                _isDecidingStationaryPivot = false;
                return TryPivot(_settings.StationaryPivots, _stationaryPivotDecisionSpeed, turnAngle);
            }

            _stationaryPivotDecisionTime += deltaTime;
            if (_stationaryPivotDecisionTime < _settings.StationaryPivotDecisionTime)
                return true;

            _isDecidingStationaryPivot = false;
            _isStationaryPivotDecisionSpent = true;
            return TryPivot(_settings.StartPivots, _stationaryPivotDecisionSpeed, turnAngle);
        }

        // To the last direction given, which outlasts the input being released.
        float GetStationaryTurnAngle(Quaternion rotation) =>
            Vector3.SignedAngle(rotation * Vector3.forward, _lastInputDirection, Vector3.up);

        bool TryPivot(IPivotProfile[] pivots, float speed, float turnAngle)
        {
            foreach (var pivot in pivots)
            {
                if (pivot.Matches(speed, turnAngle) && pivot.Id is FootVariantId pivotId)
                {
                    Pivot(pivotId);
                    return true;
                }
            }

            return false;
        }

        static bool AnyPivotMatches(IPivotProfile[] pivots, float speed, float turnAngle)
        {
            foreach (var pivot in pivots)
            {
                if (pivot.Matches(speed, turnAngle))
                    return true;
            }

            return false;
        }

        bool IsInAnyPivotAngleRange() =>
            IsInAngleRange(_settings.StationaryPivots) ||
            IsInAngleRange(_settings.StartPivots) ||
            IsInAngleRange(_settings.MovingPivots);

        bool IsInAngleRange(IPivotProfile[] pivots)
        {
            foreach (var pivot in pivots)
            {
                if (pivot.IsInAngleRange(_turnAngle))
                    return true;
            }

            return false;
        }

        // Called before the step's speed is worked out, so _horizontalSpeed is still the speed coming into the turn.
        // Not in the air or while maneuvers are disabled (no pivots then), nor while pivots are suppressed, which
        // would match the same pivot again once the suppression ends.
        void TrackSharpTurn(Quaternion rotation, bool isAirborne)
        {
            if (isAirborne || _maneuversDisabled || _suppressPivotsUntilTurned ||
                Mathf.Abs(_turnAngle) < _settings.SharpTurnAngle)
            {
                _isSharpTurning = false;
                return;
            }

            if (_isSharpTurning) return;

            _isSharpTurning = true;
            _sharpTurnStartRotation = rotation;
            _sharpTurnStartSpeed = _horizontalSpeed;
        }

        bool CheckForMovingPivots(out IPivotProfile matchingPivot)
        {
            var speed = _horizontalSpeed;
            var turnAngle = _turnAngle;

            if (_isSharpTurning)
            {
                speed = _sharpTurnStartSpeed;
                turnAngle = Vector3.SignedAngle(
                    _sharpTurnStartRotation * Vector3.forward,
                    _input.normalized,
                    Vector3.up);
            }

            foreach (var pivot in _settings.MovingPivots)
            {
                if (pivot.Matches(speed, turnAngle))
                {
                    matchingPivot = pivot;
                    return true;
                }
            }

            matchingPivot = null;
            return false;
        }

        void HandleFalling(float deltaTime)
        {
            var isGrounded = _isGrounded;
            var positionY = _motor.Position.y;

            // Coyote time counts from leaving the ground, however far the character has dropped.
            // The fall itself (FallBegan, landings) still waits for FallDistance.
            _timeSinceGrounded = isGrounded
                ? 0f
                : _timeSinceGrounded + deltaTime;

            // How far below _groundedY the character is, measured before landing resets it: what fall and jump
            // landings match on. Like the destination's landings, it's the drop from where the character left the
            // ground (or the highest it has been since, outside a jump) to where it landed.
            _landingDrop = Mathf.Max(0f, _groundedY - positionY);

            if (isGrounded)
                _groundedY = positionY;
            else if (!_isJumping)
                _groundedY = Mathf.Max(_groundedY, positionY);

            _fallDistance = Mathf.Max(0f, _groundedY - positionY);

            var isFalling = !isGrounded && _fallDistance >= _settings.FallDistance;
            if (isFalling != _isFalling)
            {
                _isFalling = isFalling;
                if (_isFalling)
                {
                    FallBegan?.Invoke();
                    return;
                }

                foreach (var landing in _settings.FallLandings)
                {
                    if (landing.Matches(_horizontalSpeed, _landingDrop) && landing.Id is int landingId)
                    {
                        Land(landingId);
                        break;
                    }
                }

                FallEnded?.Invoke();
            }
        }

        void CalculateHorizontalSpeed(float deltaTime, bool isAirborne)
        {
            if (_isAwaitingJumpTrigger)
                return;

            if (isAirborne)
            {
                // Held, the speed stays as it was; walls still cap it. Kept up to date either way for landings,
                // which match on it, and for carrying on once landed.
                if (!HoldsMomentum)
                    SteerInTheAir(deltaTime);

                return;
            }

            // Held still while landing, and while deciding a stationary pivot, so it turns from where it stands.
            if (_isLanding || _isDecidingStationaryPivot)
            {
                _horizontalSpeed = 0;
                return;
            }

            var targetSpeed = GetTargetSpeed();
            var acceleration = GetAcceleration(targetSpeed);

            var speed = Mathf.MoveTowards(
                _horizontalSpeed,
                targetSpeed,
                acceleration * deltaTime);

            // Not changing direction while realigning (see _isRealigningAfterStrafe), so not limited for a sharp turn.
            _horizontalSpeed = _isRealigningAfterStrafe ? speed : LimitForSharpTurn(speed);
        }

        float LimitForSharpTurn(float speed)
        {
            if (Mathf.Abs(_turnAngle) >= _settings.ReversalAngle)
                return Mathf.Min(speed, _settings.WalkSpeed);

            if (Mathf.Abs(_turnAngle) >= _settings.SharpTurnAngle)
                return Mathf.Min(speed, _settings.RunSpeed);

            return speed;
        }

        // Returns true when a jump begins this step.
        bool CalculateVerticalSpeed(float deltaTime)
        {
            var isGrounded = _isGrounded;

            if (_jump)
            {
                _jump = false;
                _isJumping = true;
                _verticalSpeed = Mathf.Sqrt(_settings.JumpHeight * -2f * _settings.Gravity);
                JumpBegan?.Invoke();
                return true;
            }

            if (_isJumping && isGrounded && _verticalSpeed <= 0f)
            {
                _isJumping = false;
                JumpEnded?.Invoke();

                if (!_isLanding)
                {
                    foreach (var landing in _settings.JumpLandings)
                    {
                        if (landing.Matches(_horizontalSpeed, _landingDrop) && landing.Id is int landingId)
                        {
                            Land(landingId);
                            break;
                        }
                    }
                }
            }

            if (!isGrounded)
            {
                // Left the ground without jumping (walked off a ledge, or lost it going downhill): the fall starts
                // at FallStartSpeed rather than from still.
                if (_wasGrounded && !_isJumping)
                    _verticalSpeed = Mathf.Min(_verticalSpeed, -_settings.FallStartSpeed);

                _wasGrounded = false;
                _verticalSpeed += _settings.Gravity * deltaTime;
                return false;
            }

            // On the ground: no speed down. Motors keep the character on the ground their own way (the
            // CharacterController motor pushes down, the others snap).
            _wasGrounded = true;
            _verticalSpeed = Mathf.Max(0f, _verticalSpeed);

            return false;
        }

        // On the ground the direction follows the input straight away (turning limits the speed instead). In the
        // air the velocity changes at the ground rates: what's across or against the input slows at Deceleration,
        // and what's along it speeds up at Acceleration (or slows at Deceleration, above the target speed). So
        // reversing slows to a stop, then speeds up the other way. Without input it all slows at Deceleration.
        void SteerInTheAir(float deltaTime)
        {
            var target = _input.normalized * GetTargetSpeed();
            var targetSpeed = target.magnitude;
            var direction = targetSpeed > 0.0001f ? target / targetSpeed : Vector3.zero;

            var along = Vector3.Dot(_momentum, direction);
            var across = _momentum - direction * along;

            across = Vector3.MoveTowards(across, Vector3.zero, _settings.Deceleration * deltaTime);

            var rate = along >= 0f && along < targetSpeed
                ? _settings.Acceleration
                : _settings.Deceleration;

            // Keeping momentum, a smaller input the way it's going (a stick on its way back to the centre) doesn't
            // slow it, just as no input doesn't: only steering across or against it does.
            var keepsSpeedAlong = _settings.AirborneMovement == AirborneMovement.ControlledKeepsMomentum &&
                                  along > targetSpeed;

            if (!keepsSpeedAlong)
                along = Mathf.MoveTowards(along, targetSpeed, rate * deltaTime);

            _momentum = across + direction * along;
            _horizontalSpeed = _momentum.magnitude;
        }

        void ManageCollisions(MotorMoveResult result)
        {
            var isAirborne = IsAirborne;
            var blocked = result.BlockedSideways && (_input.sqrMagnitude > 0.001f || isAirborne);

            if (!blocked)
                return;

            _horizontalSpeed = Mathf.Min(
                _horizontalSpeed,
                _velocity.magnitude);

            if (isAirborne)
            {
                // The velocity in the air carries on as the move turned out: stopped by a wall, or sliding along it.
                _momentum = Vector3.ProjectOnPlane(_velocity, Vector3.up);
                _horizontalSpeed = Mathf.Min(_horizontalSpeed, _momentum.magnitude);
            }
        }

        Vector3 GetVelocity(Quaternion rotation, bool isAirborne)
        {
            var velocity = GetHorizontalVelocity(rotation, isAirborne);
            _momentum = velocity;
            velocity.y = _verticalSpeed;
            return velocity;
        }

        Vector3 GetHorizontalVelocity(Quaternion rotation, bool isAirborne)
        {
            // Steered or held by CalculateHorizontalSpeed.
            if (isAirborne)
                return _momentum;

            if (HasMoveInput)
                return _input.normalized * _horizontalSpeed;

            return rotation * Vector3.forward * _horizontalSpeed;
        }

        // The selected speed scaled by how far the input goes (a stick part of the way; at most 1, see Move), so
        // pivots, jumps and landings match on the speed the character really moves at. The velocity then follows
        // the input's direction only (GetHorizontalVelocity, SteerInTheAir), so it isn't scaled twice.
        float GetTargetSpeed()
        {
            if (_input.sqrMagnitude < 0.001f)
                return 0f;

            // However little a stick is pushed, not slower than MinimumMoveSpeed (nor faster than the selected
            // speed for it), so the character doesn't hold speeds its walk animation can't keep pace with.
            var selectedSpeed = GetSelectedSpeed();
            var minimumSpeed = Mathf.Min(_settings.MinimumMoveSpeed, selectedSpeed);

            return Mathf.Max(selectedSpeed * _input.magnitude, minimumSpeed);
        }

        // Strafing has its own walk and run speeds (when set), for strafe animations that move at their own
        // speed, and doesn't sprint: sprinting runs, overriding walk as it does otherwise.
        float GetSelectedSpeed()
        {
            if (Strafe)
                return Walk && !Sprint ? StrafeWalkSpeed : StrafeRunSpeed;
            if (Sprint)
                return _settings.SprintSpeed;
            if (Walk)
                return _settings.WalkSpeed;
            return _settings.RunSpeed;
        }

        float StrafeWalkSpeed => _settings.StrafeWalkSpeed > 0f ? _settings.StrafeWalkSpeed : _settings.WalkSpeed;

        float StrafeRunSpeed => _settings.StrafeRunSpeed > 0f ? _settings.StrafeRunSpeed : _settings.RunSpeed;

        float GetAcceleration(float targetSpeed)
        {
            return targetSpeed > _horizontalSpeed
                ? _settings.Acceleration
                : _settings.Deceleration;
        }

        void Pivot(FootVariantId pivotId)
        {
            _isPivoting = true;
            _isSharpTurning = false;
            _pivotStartRotation = _motor.Rotation;
            _pivotId = pivotId;
            _pivotWaitTime = 0f;
            PivotRequested?.Invoke(pivotId);
        }

        void Land(int landId)
        {
            // Whatever holds locomotion, or disabled its maneuvers, is playing its own animation.
            if (IsHeld || _maneuversDisabled)
                return;

            _isLanding = true;
            _landingId = landId;
            _landingWaitTime = 0f;
            LandingRequested?.Invoke(landId);
        }
    }
}