using Strawhenge.Navigation.Unity.Destination;
using UnityEditor;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor
{
    // Sets up a character (CharacterSetupGenerator) on the root GameObject chosen, listing what it will add before
    // it does. Can be run again on a character already set up: it only adds what's missing.
    class CharacterSetupWizard : ScriptableWizard
    {
        const string Name = "Set Up Character";

        [Tooltip("The character's root: the GameObject that moves. The motor, NavMeshAgent and NavMeshObstacle go " +
                 "on it, and the other scripts on a child.")]
        [SerializeField] GameObject _root;

        [Tooltip("Ignored if the root already has a motor.")]
        [SerializeField] CharacterSetupMotor _motor;

        [Tooltip("Direct control: input, or an NPC's own steering.")]
        [SerializeField] bool _locomotion = true;

        [Tooltip("Going to a destination on the NavMesh. With Locomotion too, LocomotionToggleScript switches " +
                 "between them.")]
        [SerializeField] bool _destination = true;

        [Tooltip("A NavMeshObstacle beside the NavMeshAgent, so other agents avoid the character while it isn't " +
                 "on a trip.")]
        [SerializeField] bool _obstacle = true;

        [Tooltip("FacingScript, to face a point or a transform.")]
        [SerializeField] bool _facing = true;

        [Tooltip("WarpScript, to put the character somewhere else straight away.")]
        [SerializeField] bool _warp = true;

        [Tooltip("Drive the character's Animator from its movement: the movement sources, their manager and " +
                 "MovementAnimationSyncScript.")]
        [SerializeField] bool _animation = true;

        [Tooltip("The character's Animator, on the root or below it. Found when the root is chosen.")]
        [SerializeField] Animator _animator;

        [Tooltip("RootMotionRelayScript on the Animator's GameObject, so the motor takes pivots' and holds' root " +
                 "motion.")]
        [SerializeField] bool _rootMotionRelay = true;

        [Tooltip("Optional. Left out, the scripts use their defaults, with a warning, until set.")]
        [SerializeField] LocomotionSettingsScriptableObject _locomotionSettings;

        [Tooltip("Optional.")]
        [SerializeField] DestinationSettingsScriptableObject _destinationSettings;

        [Tooltip("Optional: the area masks and costs for ordinary and leisurely trips.")]
        [SerializeField] NavMeshAgentModesScriptableObject _agentModes;

        [Tooltip("Optional: what the character's animation clips are like (their speeds and cycle timing).")]
        [SerializeField] AnimationClipsSettingsScriptableObject _clipsSettings;

        [Tooltip("The child of the root the scripts go on. One already there with this name is used.")]
        [SerializeField] string _childName = CharacterSetupArgs.DefaultChildName;

        // The root the Animator was last found on, so it's found again only when the root changes.
        GameObject _animatorFoundOn;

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

        void OnWizardUpdate() => Validate();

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
            Animator = _animation ? _animator : null,
            RootMotionRelay = _rootMotionRelay,
            LocomotionSettings = _locomotionSettings,
            DestinationSettings = _destinationSettings,
            AgentModes = _agentModes,
            ClipsSettings = _clipsSettings,
            ChildName = _childName == null ? null : _childName.Trim()
        };

        void Validate()
        {
            if (_animatorFoundOn != _root)
            {
                _animatorFoundOn = _root;
                _animator = _root != null ? _root.GetComponentInChildren<Animator>(includeInactive: true) : null;
            }

            errorString = FindProblem();
            isValid = errorString.Length == 0;

            helpString = isValid
                ? CharacterSetupGenerator.Preview(_root, CreateArgs()).Describe("Will add:", "Already there:")
                : "Sets up a character: the motor, NavMeshAgent and NavMeshObstacle on its root, and the other " +
                  "scripts on a child, with every reference between them set.";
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
