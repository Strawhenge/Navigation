using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using System.Collections.Generic;
using UnityEngine;
using ILogger = Strawhenge.Common.Logging.ILogger;

namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings.Resolver
{
    // Which clips settings go with each Animator controller, for every MovementAnimationSyncScript. Each finds the one
    // in use (Current) in its Start, after every Awake and OnEnable, and asks it again whenever its Animator is given
    // another controller. One in use at a time. It must be loaded with the characters or before them (e.g. in a
    // bootstrap scene): characters that have already started don't pick up one enabled later.
    public partial class AnimationClipsSettingsResolverScript : MonoBehaviour
    {
        [Tooltip("The controllers known up front: usually the base controller and its AnimatorOverrideControllers. " +
                 "Others (e.g. a weapon's, loaded with it) can be registered at runtime, before an Animator is " +
                 "given them, so they needn't all be loaded with this.")]
        [SerializeField] AnimationClipsSettingsResolverEntry[] _entries;

        // Optional: without one, warnings go through a UnityLogger on this GameObject.
        [SerializeField] LoggerScript _logger;

        readonly Dictionary<RuntimeAnimatorController, IAnimationClipsSettings> _settings = new();
        ILogger _warningLogger;

        // The one in use, if any.
        public static Maybe<AnimationClipsSettingsResolverScript> Current { get; private set; } =
            Maybe.None<AnimationClipsSettingsResolverScript>();

        ILogger WarningLogger => _warningLogger ??= _loggerOverride ?? (_logger != null
            ? _logger.Logger
            : new UnityLogger(gameObject));

        void Awake() => AddEntries();

        void OnEnable()
        {
            if (Current.HasSome(out var current))
            {
                WarningLogger.LogWarning(
                    $"Another {nameof(AnimationClipsSettingsResolverScript)} is already in use ('{current.name}') - " +
                    "this one is ignored.");
                return;
            }

            Current = this;
        }

        void OnDisable()
        {
            if (Current.HasSome(out var current) && current == this)
                Current = Maybe.None<AnimationClipsSettingsResolverScript>();
        }

        // Takes effect when an Animator is next given the controller, so register it first. Replaces any settings
        // the controller had.
        public void Register(RuntimeAnimatorController controller, IAnimationClipsSettings settings)
        {
            if (controller == null || settings == null)
            {
                WarningLogger.LogWarning("Can't register clips settings without a controller and settings - ignoring.");
                return;
            }

            _settings[controller] = settings;
        }

        // Animators already on the controller keep its settings until they're given another one.
        public void Unregister(RuntimeAnimatorController controller)
        {
            if (controller != null)
                _settings.Remove(controller);
        }

        // False when it has none for the controller. Virtual, so a game can look them up its own way.
        public virtual bool TryGetSettings(RuntimeAnimatorController controller, out IAnimationClipsSettings settings)
        {
            if (controller == null)
            {
                settings = null;
                return false;
            }

            return _settings.TryGetValue(controller, out settings);
        }

        // For the MovementAnimationSyncScript inspector, in edit mode too, before Awake has read the entries.
        internal bool HasEntryFor(RuntimeAnimatorController controller)
        {
            if (controller == null || _entries == null)
                return false;

            foreach (var entry in _entries)
            {
                if (entry != null && entry.Controller == controller && entry.Settings != null)
                    return true;
            }

            return false;
        }

        // Registered ones made before Awake are kept: they replace an entry, as a later registration would.
        void AddEntries()
        {
            if (_entries == null)
                return;

            for (var i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];

                // Unity's ==, so a missing asset doesn't count as assigned.
                if (entry == null || entry.Controller == null || entry.Settings == null)
                {
                    WarningLogger.LogWarning($"Entry {i} is missing its controller or settings - ignoring it.");
                    continue;
                }

                if (!_settings.TryAdd(entry.Controller, entry.Settings))
                {
                    WarningLogger.LogWarning(
                        $"Entry {i} is for controller '{entry.Controller.name}', which already has clips settings - " +
                        "ignoring it.");
                }
            }
        }

        // Statics outlive play mode when Enter Play Mode Options turns domain reload off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCurrent() => Current = Maybe.None<AnimationClipsSettingsResolverScript>();
    }
}
