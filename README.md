# Strawhenge Navigation

Character movement for Unity, with the animation to match. A character can be moved in two ways, and can switch between them:

- **Locomotion**: direct control, from player input or an NPC's own steering. Walk, run, sprint, strafe, jump and fall, on a `CharacterController` or a `Rigidbody`.
- **Destination**: send a character to a point on the NavMesh, with a callback when the trip ends. Handles jumps and drops along off-mesh links.

Whichever is moving the character, its Animator follows: gaits blended to the character's real speed, plus turning animations (**pivots**), jump wind-ups and landings, chosen from data you set up in assets.

Editor tools set up the character, build the Animator layer and check it for mistakes. The package has no animation clips: bring your own.

## Requirements

- Unity **2021.3** or newer.
- Two other Strawhenge packages: `com.strawhenge.common` and `com.strawhenge.functionalutilities` (see below).
- For animation, a character with an **Animator**. A humanoid rig is recommended: without one, the package can't tell which foot is planted, so pivots and jumps always play their main version.

## Installation

Unity can't resolve Git dependencies of a Git package by itself, so add all three packages to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.strawhenge.functionalutilities": "https://github.com/Strawhenge/FunctionalUtilities.git?path=/Package#release",
    "com.strawhenge.common": "https://github.com/Strawhenge/Common.git?path=/Strawhenge.Common.Unity/Assets/Package#release",
    "com.strawhenge.navigation": "https://github.com/Strawhenge/Navigation.git?path=/Strawhenge.Navigation.Unity/Assets/Package#release"
  }
}
```

Or add them one at a time from **Window > Package Manager > + > Add package from git URL…**, in this order:

1. FunctionalUtilities

   ```
   https://github.com/Strawhenge/FunctionalUtilities.git?path=/Package#release
   ```

2. Common

   ```
   https://github.com/Strawhenge/Common.git?path=/Strawhenge.Common.Unity/Assets/Package#release
   ```

3. Navigation

   ```
   https://github.com/Strawhenge/Navigation.git?path=/Strawhenge.Navigation.Unity/Assets/Package#release
   ```

The `#release` suffix tracks the latest release. To pin a version, replace it with a specific commit hash.

**To use the package from code**, your scripts need an [assembly definition](https://docs.unity3d.com/2021.3/Documentation/Manual/ScriptCompilationAssemblyDefinitionFiles.html) that references `Strawhenge.Navigation.Unity`. Scripts outside an assembly definition can't see it.

## Quick start

### 1. Set up the character

1. Select the character's root (the GameObject that should move) in a scene or in Prefab Mode.
2. Choose **Strawhenge > Navigation > Set Up Character...** (also on the GameObject's context menu).
3. Tick what it needs, **Locomotion**, **Destination** or both, and choose a motor for Locomotion. The window lists what will be added.
4. Click **Set Up**.

The motor, `NavMeshAgent` and `NavMeshObstacle` go on the root. Everything else goes on a `Navigation` child, with the references between them set. It's one undo step, and it can be run again: it only adds what's missing.

### 2. Create the settings

Create these from **Assets > Create > Strawhenge > Navigation**, and assign them on `LocomotionScript` and `DestinationScript` (or choose them in the setup window):

| Asset | What it holds |
|---|---|
| **Locomotion Settings** | Speeds, acceleration, turning, jumping, gravity, falling, and the pivots, jumps and landings to play |
| **Destination Settings** | Speeds for jumps and drops along off-mesh links, and the pivots, jumps and landings to play on a trip |
| **NavMeshAgent Modes** (optional) | Area masks and costs for ordinary and *leisurely* trips |

Without settings, the scripts use defaults and log a warning.

### 3. Build the Animator layer

1. Choose **Strawhenge > Navigation > Navigation Animator Layer**.
2. Pick your Animator Controller, and the layer to build into: a new one, or an existing one to replace (usually the base layer). Other layers are left alone.
3. Assign your clips and click **Create**.

This adds the parameters, the locomotion and strafing blend trees, and empty places for pivots, jumps and landings. The character now moves and animates. Commit the controller before replacing a layer, as Unity's undo doesn't cover that reliably.

Run it again on a controller that already has the layer to **update** it in place, for example after changing clips or updating this package.

### 4. Move it

Locomotion, from input:

```csharp
using Strawhenge.Navigation.Unity.Locomotion;
using UnityEngine;

public class PlayerControls : MonoBehaviour
{
    [SerializeField] LocomotionScript _locomotion;

    void Update()
    {
        var controller = _locomotion.LocomotionController;

        // A world-space direction. Its length (up to 1) scales the speed, for analog sticks.
        controller.Move(new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical")));
        controller.Sprint = Input.GetKey(KeyCode.LeftShift);

        if (Input.GetKeyDown(KeyCode.Space))
            controller.Jump();
    }
}
```

`Move` keeps the last direction it was given, so call it with `Vector3.zero` to stop.

Destination, to a point:

```csharp
using Strawhenge.Navigation.Unity.Destination;
using UnityEngine;

public class Guard : MonoBehaviour
{
    [SerializeField] DestinationScript _destination;
    [SerializeField] Transform _post;

    void Start() =>
        _destination.DestinationController.GoToExactly(_post.position, speed: 2f, OnTripEnded);

    void OnTripEnded(DestinationResult result)
    {
        if (result.IsDestinationInaccessible)
            Debug.Log("Can't get there.");
    }
}
```

## Locomotion

`LocomotionScript.LocomotionController` has:

- `Move(direction)`, `Jump()`, and the `Walk`, `Sprint` and `Strafe` flags. The character runs unless `Walk` or `Sprint` is set.
- `CurrentVelocity`, `CurrentFallDistance`, `IsGrounded`, `IsAirborne`, `IsActive` and `IsHeld`.
- Events: `JumpBegan` / `JumpEnded`, `FallBegan` / `FallEnded`, `IsAirborneChanged`, `IsActiveChanged` and `HeldChanged`.

`IsAirborne` means jumping, or falling once the character has dropped the settings' fall distance (1 m by default), so stairs and small steps don't count. Use `IsGrounded` for whether it's on the ground right now.

Turn Locomotion on and off with `LocomotionScript.enabled`. On a character with a `LocomotionToggleScript` (the setup tool adds one with Destination or Restrictions), that script controls it, so use [restrictions](#taking-over-the-characters-movement) instead.

### Motors

| Motor | Use it for |
|---|---|
| `CharacterControllerMotorScript` | Most characters. Uses the `CharacterController`'s own slope and step settings. |
| `RigidbodyMotorScript` | Characters that should be part of the physics simulation. Has its own ground, slope and step settings. For pivots, it needs a `RootMotionRelayScript` beside the Animator, which the setup tool adds. |

To use another character controller, implement `ICharacterMotor` and expose it from a `CharacterMotorScript`.

## Destination

There are two kinds of request:

- **`GoToExactly`** ends at the location itself. If the character can't get all the way there, the trip ends as inaccessible.
- **`GoToApproximately`** goes to the nearest point it can reach.

For more options, build the request:

```csharp
using Strawhenge.Navigation.Unity.Destination.DestinationArgs;

controller.GoTo(DestinationArgs
    .GoToApproximately(location)
    .WithSpeed(1.5f)
    .WithinDistance(2f)    // how close counts as arrived
    .RequireCompletePath() // end as inaccessible rather than going as near as it can
    .Leisurely()           // the leisurely area mask and costs, giving way to other characters
    .Strafe()              // keep facing the same way, or the facing target
    .Callback(result => { })
    .Build());
```

To go to something that moves, give `GoToApproximately` a `Transform`, or a `Func<Vector3?>` for any other moving point:

```csharp
controller.GoTo(DestinationArgs
    .GoToApproximately(player.transform)
    .WithSpeed(5f)
    .WithinDistance(2f)
    .Build());
```

The character goes to wherever the target is now, and the trip ends once it's within `WithinDistance` of it, measured along the path. Always set a distance: without one, the character has to reach the target's exact position. If the target leaves the NavMesh, the character carries on to where it could last be reached. The `Func` is read every update, so it mustn't allocate or throw.

Every request gets exactly one callback:

| Result | Meaning |
|---|---|
| `IsAtDestination` | It arrived. |
| `IsDestinationInaccessible` | There's no way there. |
| `IsTargetLost` | Its moving target was destroyed, or its `Func` returned null. |
| `IsCancelled` | `Cancel()` was called, or, if `HasNewDestination` is also true, another request replaced it. |

It's safe to call `GoTo` or `Cancel` from a callback, so a patrol can ask for its next point there.

`Pause()` stops a trip until the pause it returns is released, and `IsLocationAccessible(location)` checks for a complete path without moving the character.

**Jumps and drops** use the off-mesh links generated when the NavMesh is baked. Manual links aren't animated: the character is put straight at the other end.

## Pivots, jumps and landings

These are optional. Without them, the character turns, jumps and lands without special animations.

Each takes two assets:

- The **pivot, jump or landing** itself is an ID that the Animator plays. **Assets > Create > Strawhenge > Navigation > Pivot...**, **Jump...** and **Landing...** create it and add its state to your Animator Controller.
- A **profile** says when to play it. Create it from the same menu, then add it to a list in the locomotion or destination settings. Where several match, the first in the list plays.

| Profile | Matches on |
|---|---|
| **Pivot Profile** | Speed, and turn angle: positive to the right, negative to the left |
| **Jump Profile** | Speed |
| **Strafe Jump Profile** | Speed, and direction relative to the facing: 0 forward, 90 right, -90 left, ±180 back |
| **Landing Profile** | Speed and fall distance |

Ranges include both ends. An upper limit can be `Infinity`.

The settings have separate lists for different moments:

- **Stationary Pivots** turn on the spot. In Locomotion they play for a tap of the input, and in Destination before a trip sets off.
- **Start Pivots** (Locomotion only) turn and move off, when the input is held from standing.
- **Moving Pivots** play for sharp turns on the move.
- **Jumps** and **Strafe Jumps** are wind-ups played before leaving the ground. With no match, the character jumps straight away.
- **Jump Landings** and **Fall Landings**.

What the clips need:

- **Pivots** need root rotation, as root motion turns the character.
- **Jumps** need an `OnJumpLaunch` animation event where the feet leave the ground. The **Jump...** tool can add it.
- **Foot versions:** tick **One Per Planted Foot** to make a mirrored copy too, so the animation starts on the right foot. Then set the profile's *Left Foot Planted* field to the left-foot asset.

A pivot or landing has to finish within the Animator wait timeout (2 seconds by default, on `LocomotionScript` and in the destination settings), so raise it for longer clips.

## Matching your clips

To stop feet sliding, the package needs to know how fast your clips move. Create an **Animation Clips Settings** asset for the Animator Controller and enter each clip's speed (the horizontal part of *Average Velocity* in the clip's inspector).

Then add an `AnimationClipsSettingsResolverScript` to the scene, with an entry pairing each controller with its settings. There's one resolver for all characters, and it must be loaded with them or before them.

Each `AnimatorOverrideController` needs its own entry. For one loaded or made at runtime, call `AnimationClipsSettingsResolverScript.Register(controller, settings)` before giving it to an Animator.

Without clips settings, default speeds are used and a warning is logged.

## Taking over the character's movement

When something else takes charge of the character, use its `MovementRestrictionsScript`. Each method returns a restriction to release when you're done:

| `MovementRestrictions` | For | Effect |
|---|---|---|
| `Disable()` | A ragdoll, a seat, a vehicle | Locomotion is turned off and trips are paused. |
| `Hold(useGravity, applyRootMotion)` | An attack or emote playing root motion | The character ignores input but still collides, and trips are paused. Pass `useGravity: false` if the clip controls the height too. |
| `DisableManeuvers()` | Grappling, carrying something | It moves as usual, but without pivots, jumps or landings. Trips avoid jumps and drops. |

```csharp
using Strawhenge.Navigation.Unity.Restrictions;
using UnityEngine;

public class Attack : MonoBehaviour
{
    [SerializeField] MovementRestrictionsScript _restrictions;

    MovementRestriction _hold;

    public void Begin() =>
        _hold ??= _restrictions.MovementRestrictions.Hold(applyRootMotion: true);

    public void End()
    {
        _hold?.Release();
        _hold = null;
    }

    void OnDisable() => End();
}
```

Several systems can hold restrictions at once, and the character moves normally again when the last is released. **Always release yours**, including when your script is disabled.

Two more scripts work whichever way the character is moving:

- **`WarpScript.Warp(position, rotation)`** puts the character somewhere else straight away. Use it rather than setting the transform.
- **`FacingScript.Set(target)`** makes the character face a point or a transform while strafing or, in Locomotion, standing still. `Clear()` stops it.

For movement this package doesn't control, such as being dragged, derive from `VelocityMovementSourceScript` and add it to `MovementSourceManagerScript`, before the Locomotion source, so the animation follows it.

## Animator details

**Strawhenge > Navigation > Check Animator Controller** finds missing parameters, transitions and behaviours. Give it your settings too, to check that every profile can be played. The `MovementAnimationSyncScript` inspector shows the same warnings.

If you edit the navigation layer by hand:

- Don't rename the parameters or change their types.
- Keep the behaviours on the Pivot and Landing sub-state machines.
- Pivot and landing states need a transition to Exit when `Pivoting` / `Landing` is false, with no exit time.
- Landing transitions from Any State need **Can Transition To Self** off.

For your own states and layers, `Move Speed`, `Strafe X` and `Strafe Y` are in metres per second.

Unity resets an Animator's parameters when it's turned off and on. The package sets its own again. To keep yours, turn on `Animator.keepAnimatorControllerStateOnDisable`.

**Upper body layers:** if a masked layer makes the chest and head shake while running, add an `UpperBodyStabilizerScript` to the character and list the layer. It needs a humanoid rig, and the layer's idle states must have no clip.

## Troubleshooting

| Problem | Likely cause |
|---|---|
| The character doesn't move | `LocomotionScript` has no motor, or a restriction or hold was never released. |
| A trip ends as inaccessible straight away | The character isn't near the NavMesh, or there's no complete path. |
| A pivot or landing never plays | There's no transition for its ID. Run **Check Animator Controller** with your settings. |
| The character freezes before jumping, then doesn't jump | The wind-up clip has no `OnJumpLaunch` event. |
| A pivot plays but the character doesn't turn | The clip has no root rotation, or the Animator has no `RootMotionRelayScript` beside it. It needs one with the Rigidbody motor, or when the Animator isn't on the character's root. |
| Feet slide | The clips settings are missing, or their speeds don't match the clips. |

In play mode, the inspectors for `DestinationScript`, `FacingScript` and `WarpScript` have buttons for trying them out.
