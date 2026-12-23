using FunctionalUtilities;
using Strawhenge.Common.Unity;
using Strawhenge.Common.Unity.Logging;
using Strawhenge.Navigation.Unity.Destination.Modes;
using Strawhenge.Navigation.Unity.Destination.Settings;
using Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks;
using Strawhenge.Navigation.Unity.Locomotion.Settings;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.CharacterSetup
{
    // Sets up a character (CharacterSetupGenerator) on the root GameObject chosen, listing what it will add before
    // it does. Can be run again on a character already set up: it only adds what's missing. Locomotion, Destination
    // and Animation are each a group, whose options show only while it's ticked.
    class CharacterSetupWizard : ScriptableWizard
    {
        const string Name = "Set Up Character";

        static readonly GUIContent LocomotionLabel = new(
            "Locomotion", "Direct control: input, or an NPC's own steering. Moved by a motor on the root.");

        static readonly GUIContent DestinationLabel = new(
            "Destination",
            "Going to a destination on the NavMesh. With Locomotion too, LocomotionToggleScript switches between " +
            "them.");

        static readonly GUIContent AnimationLabel = new(
            "Animation",
            "Drive the character's Animator from its movement: the movement sources, their manager and " +
            "MovementAnimationSyncScript.");

        [Tooltip("The character's root: the GameObject that moves. The motor, NavMeshAgent and NavMeshObstacle go " +
                 "on it, and the other scripts on a child.")]
        [SerializeField] GameObject _root;

        [Tooltip("What moves the character for Locomotion. Ignored if the root already has a motor.")]
        [SerializeField] CharacterSetupMotor _motor;

        [SerializeField] bool _locomotion = true;
        [SerializeField] bool _destination = true;

        [Tooltip("A NavMeshObstacle beside the NavMeshAgent, so other agents avoid the character while it isn't " +
                 "on a trip.")]
        [SerializeField] bool _obstacle = true;

        [Tooltip("FacingScript, to face a point or a transform.")]
        [SerializeField] bool _facing = true;

        [Tooltip("WarpScript, to put the character somewhere else straight away.")]
        [SerializeField] bool _warp = true;

        [Tooltip("MovementRestrictionsScript, which systems taking charge of the character's movement call to " +
                 "disable or hold it (a ragdoll, a seat, an attack playing root motion).")]
        [SerializeField] bool _restrictions = true;

        [SerializeField] bool _animation = true;

        [Tooltip("The character's Animator, on the root or below it. Found when the root is chosen.")]
        [SerializeField] Animator _animator;

        [Tooltip("RootMotionRelayScript on the Animator's GameObject, so the Rigidbody motor turns during pivots. " +
                 "Characters without pivots don't need one.")]
        [SerializeField] bool _rootMotionRelay = true;

        [Tooltip("Optional. Left out, the scripts use their defaults, with a warning, until set.")]
        [SerializeField] LocomotionSettingsScriptableObject _locomotionSettings;

        [Tooltip("Optional.")]
        [SerializeField] DestinationSettingsScriptableObject _destinationSettings;

        [Tooltip("Optional: the area masks and costs for ordinary and leisurely trips.")]
        [SerializeField] NavMeshAgentModesScriptableObject _agentModes;

        [Tooltip("The child of the root the scripts go on, with Locomotion's and Destination's on children of it. " +
                 "One already there with this name is used.")]
        [SerializeField] string _childName = CharacterSetupArgs.DefaultChildName;

        [Tooltip("Optional: set on every script with a logger field. Found on the root when it's chosen.")]
        [SerializeField] LoggerScript _logger;

        SerializedObject _serializedWizard;

        // The root the Animator and logger were last found on, so they're found again only when the root changes.
        GameObject _foundOn;

        // What it will add and what's already there, or what it does while the choices aren't valid. Drawn below the
        // fields, above the button, rather than as the wizard's help string, which goes above them.
        string _preview = string.Empty;
        Vector2 _scroll;

        [MenuItem("Strawhenge/Navigation/" + Name + "...")]
        static void ShowWizard() => Open(Selection.activeGameObject);

        [MenuItem("GameObject/Strawhenge/Navigation/" + Name + "...", priority = 20)]
        static void ShowWizardForSelection() => Open(Selection.activeGameObject);

        static void Open(GameObject root)
        {
            var wizard = DisplayWizard<CharacterSetupWizard>(Name, "Set Up");
            wizard._root = root;
            wizard.Validate();
        }

        // The CharacterController motor needs no choice: it's assumed to be on the Animator's GameObject, where
        // Unity's own root motion goes through it.
        bool ShowsRelayChoice => _locomotion && _motor == CharacterSetupMotor.Rigidbody;

        void OnEnable() => _serializedWizard = new SerializedObject(this);

        void OnWizardUpdate() => Validate();

        protected override bool DrawWizardGUI()
        {
            _serializedWizard.Update();
            EditorGUI.BeginChangeCheck();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            Field(nameof(_root));
            Field(nameof(_childName));
            Field(nameof(_logger));

            if (Group(nameof(_locomotion), LocomotionLabel))
                Fields(nameof(_motor), nameof(_locomotionSettings));

            if (Group(nameof(_destination), DestinationLabel))
                Fields(nameof(_obstacle), nameof(_destinationSettings), nameof(_agentModes));

            if (Group(nameof(_animation), AnimationLabel))
            {
                Fields(nameof(_animator));

                if (ShowsRelayChoice)
                    Fields(nameof(_rootMotionRelay));
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Other", EditorStyles.boldLabel);
            Fields(nameof(_facing), nameof(_warp), nameof(_restrictions));

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(_preview, MessageType.Info);

            EditorGUILayout.EndScrollView();

            var changed = EditorGUI.EndChangeCheck();
            _serializedWizard.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        // A bold toggle heading the group; true while it's ticked, so its options show.
        bool Group(string toggleFieldName, GUIContent label)
        {
            var toggle = _serializedWizard.FindProperty(toggleFieldName);

            EditorGUILayout.Space();
            toggle.boolValue = EditorGUILayout.ToggleLeft(label, toggle.boolValue, EditorStyles.boldLabel);
            return toggle.boolValue;
        }

        // Indented under a group's heading.
        void Fields(params string[] fieldNames)
        {
            EditorGUI.indentLevel++;

            foreach (var fieldName in fieldNames)
                Field(fieldName);

            EditorGUI.indentLevel--;
        }

        void Field(string fieldName) => EditorGUILayout.PropertyField(_serializedWizard.FindProperty(fieldName));

        void OnWizardCreate()
        {
            var result = CharacterSetupGenerator.Generate(_root, CreateArgs());
            Selection.activeGameObject = _root;

            var report = result.Describe("Added:", "Already there:");
            var controller = _animation && _animator != null ? _animator.runtimeAnimatorController : null;

            if (!_animation)
            {
                EditorUtility.DisplayDialog(Name, report, "Close");
                return;
            }

            if (controller == null)
            {
                EditorUtility.DisplayDialog(Name, report + "\n\nThe Animator has no controller. Build the " +
                    "navigation layer into one with Strawhenge > Navigation > Navigation Animator Layer.", "Close");
                return;
            }

            var check = EditorUtility.DisplayDialog(
                Name, report + "\n\nCheck the Animator's controller now?", "Check", "Close");

            if (check)
                AnimatorControllerCheckWindow.Open(controller);
        }

        CharacterSetupArgs CreateArgs() => new()
        {
            Motor = _motor,
            Locomotion = _locomotion,
            Destination = _destination,
            Obstacle = _obstacle,
            Facing = _facing,
            Warp = _warp,
            Restrictions = _restrictions,
            Animator = _animation ? Optional(_animator) : Maybe.None<Animator>(),
            RootMotionRelay = _rootMotionRelay,
            LocomotionSettings = Optional(_locomotionSettings),
            DestinationSettings = Optional(_destinationSettings),
            AgentModes = Optional(_agentModes),
            Logger = Optional(_logger),
            ChildName = _childName == null ? string.Empty : _childName.Trim()
        };

        // Unity's ==, so a missing object counts as not set.
        static Maybe<T> Optional<T>(T value) where T : Object => value != null ? value : Maybe.None<T>();

        void Validate()
        {
            if (_foundOn != _root)
            {
                _foundOn = _root;
                _animator = _root != null ? _root.GetComponentInChildren<Animator>(includeInactive: true) : null;
                _logger = _root != null && _root.TryGetComponent(out LoggerScript logger) ? logger : null;
            }

            errorString = FindProblem();
            isValid = errorString.Length == 0;

            _preview = isValid
                ? CharacterSetupGenerator.Preview(_root, CreateArgs()).Describe("Will add:", "Already there:")
                : "Sets up a character: the motor, NavMeshAgent and NavMeshObstacle on its root, and the other " +
                  "scripts on children, with every reference between them set.";
        }

        string FindProblem()
        {
            if (_root == null)
                return "Choose the character's root: the GameObject that moves.";

            if (EditorUtility.IsPersistent(_root))
                return "That's a prefab asset: open it in Prefab Mode and choose its root there.";

            if (!_locomotion && !_destination)
                return "Choose Locomotion, Destination or both.";

            if (_animation && _animator == null)
                return "Choose the character's Animator, or untick Animation.";

            if (_animation && !_animator.transform.IsChildOf(_root.transform))
                return "The Animator must be on the character: on the root or below it.";

            if (_childName == null || _childName.Trim().Length == 0 || _childName.Contains("/"))
                return "Enter a name for the child the scripts go on.";

            return string.Empty;
        }
    }
}
