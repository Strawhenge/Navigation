using Strawhenge.Navigation.Unity.Maneuvers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.MovementSource
{
    public sealed partial class MovementSourceManagerScript : MonoBehaviour
    {
        // For the character setup tool, which sets them.
        internal const string MovementSourceScriptsFieldName = nameof(_movementSourceScripts);

        [SerializeField] MovementSourceScript[] _movementSourceScripts;

        readonly List<IMovementSource> _movementSources = new();

        IMovementSource _activeSource = NullMovementSource.Instance;

        // Raised when a different movement source becomes the active one.
        public event Action ActiveSourceChanged;

        internal event Action<FootVariantId> JumpTriggerRequested;
        public event Action JumpBegan;
        public event Action JumpEnded;
        internal event Action<FootVariantId> PivotRequested;
        public event Action FallBegan;
        public event Action FallEnded;
        internal event Action<int> LandingRequested;
        internal event Action PivotCancelled;
        internal event Action LandingCancelled;
        internal event Action JumpTriggerCancelled;

        public Vector3 CurrentVelocity => _activeSource.CurrentVelocity;

        public bool IsActive => _activeSource.IsActive;

        public bool Strafe => _activeSource.IsStrafing;

        void Awake()
        {
            InitializeMovementSources();
            RefreshActiveSource();
        }

        void OnDestroy()
        {
            UnsubscribeFromSource(_activeSource);

            foreach (var source in _movementSources)
                UnsubscribeFromSourceActivity(source);
        }

        internal void TriggerJump() => _activeSource.TriggerJump();

        internal void CompletePivot() => _activeSource.CompletePivot();

        internal void CompleteLanding() => _activeSource.CompleteLanding();

        void InitializeMovementSources()
        {
            _movementSources.Clear();

            if (_movementSourceScripts == null)
                return;

            foreach (var movementSourceScript in _movementSourceScripts)
            {
                if (movementSourceScript == null)
                    continue;

                var movementSource = movementSourceScript.MovementSource;
                if (movementSource == null ||
                    ReferenceEquals(movementSource, NullMovementSource.Instance) ||
                    _movementSources.Contains(movementSource))
                    continue;

                _movementSources.Add(movementSource);
                SubscribeToSourceActivity(movementSource);
            }
        }

        void RefreshActiveSource()
        {
            var nextSource = GetFirstActiveSource();
            if (ReferenceEquals(_activeSource, nextSource))
                return;

            UnsubscribeFromSource(_activeSource);
            _activeSource = nextSource;
            SubscribeToSource(_activeSource);

            ActiveSourceChanged?.Invoke();
        }

        IMovementSource GetFirstActiveSource()
        {
            foreach (var source in _movementSources)
            {
                if (source.IsActive)
                    return source;
            }

            return NullMovementSource.Instance;
        }

        void SubscribeToSourceActivity(IMovementSource source)
        {
            if (source == null)
                return;

            source.IsActiveChanged += OnSourceIsActiveChanged;
        }

        void UnsubscribeFromSourceActivity(IMovementSource source)
        {
            if (source == null)
                return;

            source.IsActiveChanged -= OnSourceIsActiveChanged;
        }

        void SubscribeToSource(IMovementSource source)
        {
            if (source == null)
                return;

            source.JumpTriggerRequested += OnJumpTriggerRequested;
            source.JumpBegan += OnJumpBegan;
            source.JumpEnded += OnJumpEnded;
            source.PivotRequested += OnPivotRequested;
            source.FallBegan += OnFallBegan;
            source.FallEnded += OnFallEnded;
            source.LandingRequested += OnLandingRequested;
            source.PivotCancelled += OnPivotCancelled;
            source.LandingCancelled += OnLandingCancelled;
            source.JumpTriggerCancelled += OnJumpTriggerCancelled;
        }

        void UnsubscribeFromSource(IMovementSource source)
        {
            if (source == null)
                return;

            source.JumpTriggerRequested -= OnJumpTriggerRequested;
            source.JumpBegan -= OnJumpBegan;
            source.JumpEnded -= OnJumpEnded;
            source.PivotRequested -= OnPivotRequested;
            source.FallBegan -= OnFallBegan;
            source.FallEnded -= OnFallEnded;
            source.LandingRequested -= OnLandingRequested;
            source.PivotCancelled -= OnPivotCancelled;
            source.LandingCancelled -= OnLandingCancelled;
            source.JumpTriggerCancelled -= OnJumpTriggerCancelled;
        }

        void OnJumpTriggerRequested(FootVariantId jumpId) => JumpTriggerRequested?.Invoke(jumpId);

        void OnJumpBegan() => JumpBegan?.Invoke();

        void OnJumpEnded() => JumpEnded?.Invoke();

        void OnPivotRequested(FootVariantId pivotId) => PivotRequested?.Invoke(pivotId);

        void OnFallBegan() => FallBegan?.Invoke();

        void OnFallEnded() => FallEnded?.Invoke();

        void OnLandingRequested(int landingId) => LandingRequested?.Invoke(landingId);

        void OnPivotCancelled() => PivotCancelled?.Invoke();

        void OnLandingCancelled() => LandingCancelled?.Invoke();

        void OnJumpTriggerCancelled() => JumpTriggerCancelled?.Invoke();

        void OnSourceIsActiveChanged(bool isActive) => RefreshActiveSource();
    }
}