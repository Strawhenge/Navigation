using FunctionalUtilities;
using Strawhenge.Navigation.Unity.Destination;
using Strawhenge.Navigation.Unity.Locomotion;
using System;
using System.Collections.Generic;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Restrictions
{
    // Stops the character moving as usual while something else is in charge of it, one MovementRestriction per
    // reason. Reasons combine: each holds its own, and the character moves as usual again once the last is released.
    //
    // Disable: something else positions the character (a ragdoll, a seat, a vehicle). Locomotion is turned off,
    // through LocomotionToggleScript, which reads IsDisabled, and a trip is paused.
    //
    // Hold: the character plays root motion where it stands (an attack, an emote). Locomotion is held, so its motor
    // still collides and applies the root motion, and a trip is paused. With applyRootMotion, the Animator's root
    // motion is turned on last, after the hold and the pause: the pause can change the active movement source, and
    // MovementAnimationSyncScript drops a pivot (and the root motion it turned on for it) when it does. Root motion is
    // turned off again when the last hold that asked for it is released, and only if this turned it on: root motion
    // something else turned on (an emote that sets it itself) is left as it is.
    //
    // DisableManeuvers: the character moves as usual, from input or on a trip, but without pivots, jumps or landings
    // (it's grappling someone, or carrying something). It still turns, strafes and falls.
    //
    // Locomotion, Destination and the Animator are each optional: without one, that part of a restriction does
    // nothing.
    public sealed class MovementRestrictions
    {
        readonly Maybe<LocomotionController> _locomotion;
        readonly Maybe<DestinationController> _destination;
        readonly Maybe<Animator> _animator;
        readonly ILogger _logger;
        readonly HashSet<MovementRestriction> _held = new();

        int _disableCount;
        int _rootMotionCount;
        int _maneuversDisabledCount;
        bool _turnedRootMotionOn;
        bool _warnedNoAnimator;

        internal MovementRestrictions(
            Maybe<LocomotionController> locomotion,
            Maybe<DestinationController> destination,
            Maybe<Animator> animator,
            ILogger logger)
        {
            _locomotion = locomotion;
            _destination = destination;
            _animator = animator;
            _logger = logger;
        }

        // Raised only when IsDisabled changes.
        public event Action<bool> DisabledChanged;

        public bool IsDisabled => _disableCount > 0;

        public bool AreManeuversDisabled => _maneuversDisabledCount > 0;

        // Locomotion off (through LocomotionToggleScript) and a trip paused, until the restriction is released.
        public MovementRestriction Disable()
        {
            // Locomotion is turned off before the pause: the pause alone would turn it on (a paused trip leaves the
            // character to Locomotion).
            _disableCount++;

            if (_disableCount == 1)
                DisabledChanged?.Invoke(true);

            var restriction = new MovementRestriction(
                this,
                hold: Maybe.None<LocomotionHold>(),
                pause: _destination.Map(destination => destination.Pause()),
                disables: true,
                appliesRootMotion: false,
                disablesManeuvers: false);

            _held.Add(restriction);
            return restriction;
        }

        // Locomotion held (useGravity: false when whatever moves the character owns its height too) and a trip
        // paused, until the restriction is released. applyRootMotion turns the Animator's root motion on.
        public MovementRestriction Hold(bool useGravity = true, bool applyRootMotion = false)
        {
            var restriction = new MovementRestriction(
                this,
                hold: _locomotion.Map(locomotion => locomotion.Hold(useGravity)),
                pause: _destination.Map(destination => destination.Pause()),
                disables: false,
                appliesRootMotion: applyRootMotion,
                disablesManeuvers: false);

            _held.Add(restriction);

            if (applyRootMotion)
            {
                _rootMotionCount++;

                if (_rootMotionCount == 1)
                    TurnRootMotionOn();
            }

            return restriction;
        }

        // No pivots, jumps or landings until the restriction is released; the character otherwise moves as usual. One
        // being waited for is cancelled, and a jump or drop already under way finishes. A trip goes round jumps and
        // drops: with no other way, it ends as one that can't reach its destination does.
        public MovementRestriction DisableManeuvers()
        {
            var restriction = new MovementRestriction(
                this,
                hold: Maybe.None<LocomotionHold>(),
                pause: Maybe.None<DestinationPause>(),
                disables: false,
                appliesRootMotion: false,
                disablesManeuvers: true);

            _held.Add(restriction);
            _maneuversDisabledCount++;

            if (_maneuversDisabledCount == 1)
                SetManeuversDisabled(true);

            return restriction;
        }

        // Every restriction held, as when the character is disabled or destroyed.
        internal void ReleaseAll()
        {
            var held = new MovementRestriction[_held.Count];
            _held.CopyTo(held);

            foreach (var restriction in held)
                restriction.Release();
        }

        internal void Release(MovementRestriction restriction)
        {
            if (!_held.Remove(restriction))
                return;

            if (restriction.AppliesRootMotion)
            {
                _rootMotionCount--;

                if (_rootMotionCount == 0)
                    TurnRootMotionOff();
            }

            if (restriction.DisablesManeuvers)
            {
                _maneuversDisabledCount--;

                if (_maneuversDisabledCount == 0)
                    SetManeuversDisabled(false);
            }

            if (restriction.Hold.HasSome(out var hold))
                hold.Release();

            if (restriction.Pause.HasSome(out var pause))
                pause.Release();

            if (!restriction.Disables)
                return;

            _disableCount--;

            if (_disableCount == 0)
                DisabledChanged?.Invoke(false);
        }

        void SetManeuversDisabled(bool disabled)
        {
            if (_locomotion.HasSome(out var locomotion))
                locomotion.SetManeuversDisabled(disabled);

            if (_destination.HasSome(out var destination))
                destination.SetManeuversDisabled(disabled);
        }

        void TurnRootMotionOn()
        {
            // Unity's == too: the Animator may have been destroyed since.
            if (!_animator.HasSome(out var animator) || animator == null)
            {
                WarnNoAnimator();
                return;
            }

            if (animator.applyRootMotion)
                return;

            animator.applyRootMotion = true;
            _turnedRootMotionOn = true;
        }

        void TurnRootMotionOff()
        {
            if (!_turnedRootMotionOn)
                return;

            _turnedRootMotionOn = false;

            if (_animator.HasSome(out var animator) && animator != null)
                animator.applyRootMotion = false;
        }

        void WarnNoAnimator()
        {
            if (_warnedNoAnimator)
                return;

            _warnedNoAnimator = true;
            _logger.LogWarning("A hold asked for root motion, but there's no Animator to turn it on.");
        }
    }
}