# Game Systems

This document describes the gameplay systems currently present in the project, how to use them, and how their logic is organized. Update this file whenever a system is added, removed, or meaningfully changed.

## Project Conventions

- Runtime gameplay code is written in C#.
- Current gameplay scripts are primarily under `Assets/Scipts`.
- The project uses Unity Starter Assets and the Unity Input System.

## Game Event System

### Purpose

The game event system broadcasts important facts across otherwise independent gameplay systems. It is reserved for cross-system events such as player death and game over. Object-specific changes such as damage, health changes, gravity changes, and interaction focus remain local C# events owned by the relevant object.

### Main Scripts

- `Assets/Scipts/System/Events/Core/IGameEvent.cs`
  - Marker interface implemented by every event type published through the global event system.
- `Assets/Scipts/System/Events/Core/GameEventSystem.cs`
  - Persistent scene singleton that stores subscribers by concrete event type.
  - Provides type-safe `Subscribe`, `Unsubscribe`, and `Publish` operations.
  - Publishes synchronously using a snapshot of the current subscribers.
  - Isolates subscriber exceptions so one failing subscriber does not prevent the remaining subscribers from running.

### Communication Rules

- Use direct method calls for commands with a known receiver, required result, or required execution order.
- Use local C# events for facts owned by a specific object, such as damage or `GravitySystem.GravityChanged`.
- Use `GameEventSystem` only for important facts that cross system boundaries.
- Subscribe in `OnEnable` and unsubscribe in `OnDisable` unless a component explicitly requires a different lifetime.
- Subscriber execution order is not guaranteed and must not coordinate ordered gameplay logic.
- Events announce state changes but do not own authoritative game state.

### Scene Setup

1. Add one `GameEventSystem` component to a dedicated object in the startup scene.
2. Do not add another instance in later scenes. The original object persists through scene loads.

## Combat Health and Damage

### Purpose

The combat health and damage layer separates health state from combat context. `HealthComponent` owns only health values and depletion rules. `DamageReceiver` accepts resolved damage with its source context, applies the final amount to health, and publishes local combat events.

### Main Scripts

- `Assets/Scipts/System/HealthComponent.cs`
  - Owns current, starting, and maximum health.
  - Clamps health values and determines when health becomes depleted.
  - Raises local `HealthChanged` and `HealthDepleted` events.
  - Does not inspect attackers, hit positions, damage types, armor, teams, or resistances.
- `Assets/Scipts/System/Combat/DamageReceiver.cs`
  - Is the public damage entry point for an object.
  - Requires and references a `HealthComponent`.
  - Treats `DamageInfo.Amount` as the final resolved damage amount.
  - Raises detailed local `DamageReceived` and `Killed` events after health accepts the damage.
- `Assets/Scipts/System/Combat/DamageInfo.cs`
  - Carries damage amount, source, instigator, hit position, direction, and type.
- `Assets/Scipts/System/Combat/DamageResult.cs`
  - Reports whether damage was applied, the actual health change, and whether it depleted health.

### Runtime Flow

1. A weapon, projectile, or future damage resolver creates a `DamageInfo`.
2. The caller sends the resolved information to `DamageReceiver.ReceiveDamage`.
3. `DamageReceiver` passes only the final amount to `HealthComponent.ApplyDamage`.
4. `HealthComponent` updates and clamps its authoritative health state.
5. Health state events are raised by `HealthComponent`.
6. `DamageReceiver` raises detailed combat events with the original damage context.

### Usage Rules

- External combat code must send damage through `DamageReceiver`; it must not modify health directly.
- Damage calculation rules such as armor, resistance, critical hits, friendly fire, and distance attenuation belong in a separate resolver before `ReceiveDamage`.
- `HealthChanged` and `HealthDepleted` describe health state only.
- `DamageReceived` and `Killed` carry combat context and are the appropriate source for hit reactions and player-death relays.

## Temporary Wall Run Prototype

### Status

The wall-run prototype is isolated under `Assets/Scipts/Temporary/WallRunPrototype`. It is not connected to `ThirdPersonController`, does not move the player by itself, and has not been validated in a Unity scene. It must remain a temporary prototype until its detection, movement, and animation behavior can be tested.

### Purpose

The prototype detects explicitly marked wall-run surfaces and calculates wall-running, passive wall-sliding, and wall-jump velocities. It does not change global gravity or align the character controller's up axis to the wall. The player's visual model can later use animation, lean, and IK to appear planted against the wall while the collision capsule remains upright.

### Main Scripts

- `WallRunSettings.cs`
  - ScriptableObject containing detection, running, sliding, adhesion, cooldown, and wall-jump tuning.
- `WallRunnableSurface.cs`
  - Marker placed on walls that explicitly permit wall running.
  - Supports bidirectional or authored one-way running and per-surface entry-speed overrides.
- `WallRunDetector.cs`
  - Uses upper and lower side sphere casts to reject narrow edges and invalid walls.
  - Uses `transform.up` as the character-relative up direction and has no direct dependency on `GravitySystem`.
- `WallRunMotor.cs`
  - Owns the temporary `Inactive`, `Running`, `Sliding`, and `Cooldown` state machine.
  - Produces a `WallRunMotion` velocity result but never calls `CharacterController.Move`.
- `WallRunDebugView.cs`
  - Draws the latest detected contact point and wall normal when the object is selected.

### Intended Integration

1. The character controller supplies grounded state, current velocity, world-space desired movement direction, input presence, jump input, and delta time to `WallRunMotor.Tick`.
2. When `WallRunMotion.OverridesNormalMovement` is true, the normal gravity and movement calculation is skipped for that frame.
3. `ThirdPersonController` remains the only component that calls `CharacterController.Move`.
4. Animator parameters and visual-model lean are driven from `WallRunMotor.State` and `WallRunContact.Side`.
5. Formal integration must be documented here only after scene validation succeeds.

## Interaction System

### Purpose

The interaction system lets the player press `F` near configured objects to trigger gameplay behavior such as moving an elevator or picking up an item.

### Main Scripts

- `Assets/Scipts/Interaction/PlayerInteractor.cs`
  - Attach this to the player.
  - Detects nearby interactables with `Physics.OverlapSphereNonAlloc`.
  - Collects every valid interactable in range and automatically expands its collider buffer when needed.
  - Sorts candidates into configurable distance groups, then sorts each group by `Interactable.Order`.
  - Selects the first sorted candidate by default and preserves the selected object while it remains available.
  - Uses the mouse wheel to move the selection up or down without wrapping at the list ends.
  - Uses the selected candidate as the target for `F`.
  - Uses `Keyboard.current.fKey.wasPressedThisFrame` for interaction input.
  - Raises focus changes for prompt UI.

- `Assets/Scipts/Interaction/Interactable.cs`
  - Attach this to objects that can be interacted with.
  - Stores interaction configuration only.
  - Does not contain specific gameplay behavior.

- `Assets/Scipts/Interaction/InteractionManager.cs`
  - Attach one instance to a scene object.
  - Dispatches interaction requests to the registered handler for the configured `InteractionType`.
  - Registers built-in handlers in code.

- `Assets/Scipts/Interaction/InteractionPromptUI.cs`
  - Attach this to the screen prompt UI.
  - Uses `TMP_Text`.
  - Clones a configured TMP text template into one independent child object per prompt.
  - Reuses generated text objects instead of repeatedly creating and destroying them.
  - Displays the selected prompt with `FontStyles.Bold`.
  - Keeps the selected prompt inside the `ScrollRect` viewport.
  - Uses `CanvasGroup` to show or hide the prompt list.
  - Uses the `ScrollRect` as a viewport while selection controls its scroll position.

- `Assets/Scipts/Interaction/InteractionType.cs`
  - Defines the interaction enum.
  - Current values: `None`, `Elevator`, `Pickup`, `Door`, `Dialogue`, `GravityChange`.

- `Assets/Scipts/Interaction/InteractionContext.cs`
  - Carries interaction data from an `Interactable` to the `InteractionManager`.
  - Includes the interactable, interactor, type, id, and target.

- `Assets/Scipts/Interaction/IInteractionHandler.cs`
  - Interface for behavior handlers.

- `Assets/Scipts/Interaction/ElevatorInteractionHandler.cs`
  - Handles `InteractionType.Elevator`.
  - Finds `ElevatorSystem` from the target and calls `MoveElevator()`.

- `Assets/Scipts/Interaction/PickupInteractionHandler.cs`
  - Handles `InteractionType.Pickup`.
  - Currently logs the pickup id and destroys the target object.

- `Assets/Scipts/Interaction/GravityChangeInteractionHandler.cs`
  - Handles `InteractionType.GravityChange`.
  - Finds `GravityChangePoint` from the interaction target and asks it to begin a gravity transition for the interactor.

### Scene Setup

1. Add `PlayerInteractor` to the player object.
2. Add one scene object named `InteractionManager` and attach `InteractionManager`.
3. Add `Interactable` to each object that can be used.
4. Configure the interactable:
   - `Interaction Type`: the behavior category, such as `Elevator` or `Pickup`.
   - `Interaction Id`: stable id for this specific interaction, such as `elevator_main_01`.
   - `Target`: the object the handler should act on. If empty, the interactable object is used.
   - `Prompt Text`: text shown by the prompt UI.
   - `Order`: lower values appear first when interactables are in the same distance group.
   - `Interaction Range`: maximum usable distance.
   - `Require Line Of Sight`: whether the player must have a clear ray to the object.
   - `Can Interact Once`: whether successful interaction disables future interactions.

### Prompt UI Setup

1. Create this hierarchy under a Canvas:
   - A prompt viewport with `ScrollRect`, `RectMask2D`, a transparent raycastable `Image`, and `CanvasGroup`.
   - A content child with `VerticalLayoutGroup` and vertically preferred `ContentSizeFitter`.
   - One inactive TMP text child under the content object to use as the template.
2. Add `InteractionPromptUI` to the prompt viewport.
3. Assign:
   - `Player Interactor`: the player component.
   - `Content Root`: the object with `VerticalLayoutGroup`.
   - `Prompt Text Template`: the TMP text child used as the visual template.
   - `Scroll Rect`: the prompt viewport's `ScrollRect`.
   - `Canvas Group`: the prompt viewport's `CanvasGroup`.
   - `Prompt Format`: for example `{0}` or `[F] {0}`.
4. Set the `ScrollRect` to vertical-only and assign its content and viewport.

The `Playground` scene is configured as:

```text
Canvas
`-- InteractTextGroup
    `-- InteractTextContent
        `-- Text (TMP)
```

`InteractTextGroup` is the viewport and `InteractTextContent` owns the vertical layout. `Text (TMP)` is inactive and is cloned at runtime for each visible prompt.

### Candidate Sorting

- `PlayerInteractor.Distance Order Tolerance` controls the distance-group size.
- Candidates are initially ordered by exact distance.
- Starting from the nearest remaining candidate, every candidate within the configured tolerance joins the same group.
- Groups stay ordered by distance.
- Inside a group, lower `Interactable.Order` values come first, followed by exact distance.
- A tolerance of `0` gives strict distance ordering except for equal-distance candidates.

### Candidate Selection

- The top candidate is selected when the list first appears.
- Scrolling the mouse wheel down selects the next candidate.
- Scrolling the mouse wheel up selects the previous candidate.
- Selection stops at the first and last candidates instead of wrapping.
- If candidates are re-sorted, the previously selected object remains selected while it is still valid.
- If the selected object leaves interaction range, selection returns to the top candidate.
- The selected TMP text uses bold styling.
- The viewport automatically scrolls when the selected TMP text moves outside the visible area.
- Pressing `F` interacts with the selected candidate.

### Runtime Flow

1. `PlayerInteractor` scans nearby colliders and removes duplicate interactables.
2. It validates range and line of sight, then builds and sorts the complete candidate list.
3. `InteractionPromptUI` creates or reuses one TMP child for every candidate.
4. The first candidate is selected by default, and mouse-wheel input changes the selection.
5. `InteractionPromptUI` makes the selected TMP child bold and keeps it visible in the viewport.
6. When the player presses `F`, `PlayerInteractor` calls `Interact` on the selected candidate.
7. `Interactable` creates an `InteractionContext`.
8. `InteractionManager.TryHandle` dispatches the context by `InteractionType`.
9. The matching handler performs the behavior.

### Extension Rules

- Do not add gameplay-specific behavior directly to `Interactable`.
- To add a new interaction kind:
  - Add a value to `InteractionType`.
  - Add a handler class implementing `IInteractionHandler`.
  - Register the handler from `InteractionManager.RegisterDefaultHandlers`.
  - Update this `System.md` entry with usage and logic notes.

## Elevator System

### Purpose

`ElevatorSystem` moves an object between a configured start position and end position over time. Its current position state is saved through `PlayerPrefs`.

### Main Script

- `Assets/Scipts/ElevatorSystem.cs`

### Usage

1. Attach `ElevatorSystem` to the elevator object.
2. Configure:
   - `SaveId`: optional stable save id. If empty, the object name is used.
   - `StartPosition`: start world position.
   - `EndPosition`: end world position.
   - `MoveTime`: movement duration.
3. If the object has a `Rigidbody`, the script makes it kinematic and uses its position.
4. To trigger it through the interaction system, add `Interactable` to a usable object and set:
   - `Interaction Type = Elevator`
   - `Target = object with ElevatorSystem`

### Runtime Flow

1. On start, the system loads whether the elevator is at the start position.
2. `MoveElevator()` toggles the target position.
3. `UpdateElevatorMovement()` lerps from current position to target position.
4. When movement finishes, the current state is saved.

## Footstep System

### Purpose

The footstep system plays context-aware footstep and landing audio based on surface type, footwear type, and movement state.

### Main Scripts

- `Assets/Scipts/FootStep/FootstepSystem.cs`
- `Assets/Scipts/FootStep/FootstepSurfaceResolver.cs`
- `Assets/Scipts/FootStep/FootstepAudioDatabase.cs`
- `Assets/Scipts/FootStep/MaterialSurfaceDatabase.cs`
- `Assets/Scipts/FootStep/SurfaceType.cs`
- `Assets/Scipts/FootStep/FootwearType.cs`
- `Assets/Scipts/FootStep/FootstepMovementState.cs`

### Usage

1. Attach `FootstepSystem` to the player.
2. Ensure `FootstepSurfaceResolver` is present.
3. Assign:
   - `FootstepAudioDatabase`
   - `AudioSource`
   - optional `CharacterController`
4. Call `PlayFootstep()` and `PlayLanding()` from animation events or movement code.

### Runtime Flow

1. `FootstepSystem` determines movement state from `CharacterController.velocity`.
2. `FootstepSurfaceResolver` resolves the current surface.
3. `FootstepAudioDatabase` selects matching clips.
4. The assigned `AudioSource` plays a randomized clip with configured pitch and volume.

## Starter Assets Third Person Controller

### Purpose

The project uses Unity Starter Assets for character movement, camera control, input collection, and the third-person player prefab.

### Main Scripts

- `Assets/StarterAssets/ThirdPersonController/Scripts/ThirdPersonController.cs`
- `Assets/StarterAssets/InputSystem/StarterAssetsInputs.cs`
- `Assets/Scipts/PlayerMode/PlayerMovementMode.cs`
- `Assets/Scipts/PlayerMode/PlayerMovementModeController.cs`
- `Assets/Scipts/PlayerMode/SideScrollModeZone.cs`

### Notes

- `StarterAssetsInputs` stores movement, look, jump, and sprint state from the Input System.
- The interaction system currently does not add input action mappings. It reads `Keyboard.current.fKey` and `Mouse.current.scroll` directly.
- `ThirdPersonController` has local modifications for moving platform support, footstep integration, and arbitrary orthogonal gravity.
- Character movement is projected onto the plane perpendicular to `GravitySystem.Up`.
- Ground probing, jumping, falling, moving-platform probing, character rotation, and camera yaw all use the current gravity frame instead of assuming world Y is up.
- `SetGameplayInputEnabled` and `ResetGravityVelocity` are used by the gravity transition sequence to safely suspend normal control.
- `PlayerMovementModeController` switches the player between normal `ThirdPerson3D` movement and `SideScroll2D` movement.
- `PlayerMovementModeController.SetMode` ignores requests for the already active mode, so repeated trigger contacts do not restart camera priorities or reset controller state.
- `PlayerMovementModeController` can temporarily disable `ThirdPersonController` gameplay input after a mode change. `SideScrollModeZone.Input Lock Duration` configures this optional pause and defaults to `0`.
- `SideScrollModeZone` is a trigger volume for 2D side-scroll segments. It supports three zone types:
  - `EnterOnly`: entering selects `SideScroll2D` and exiting does nothing. Use this for an entrance trigger when a separate exit trigger restores 3D.
  - `Area`: entering selects `SideScroll2D` and exiting restores `ThirdPerson3D`. Use this only when the trigger volume covers the full 2D gameplay section.
  - `DirectionalGate`: the trigger behaves like a boundary plane. Exiting on the positive `Gate Right Direction` side selects `SideScroll2D`; exiting on the negative side restores `ThirdPerson3D`.
- In `SideScroll2D`, `ThirdPersonController` keeps gravity, jumping, moving platforms, footsteps, and character-controller movement active, but reads only horizontal input. `move.y` is ignored, so W/S no longer move the player.
- Movement-mode changes clear look input only. Movement input is preserved so crossing a mode trigger does not create a one-frame stop.
- Optional mode-change input locks use `ThirdPersonController.SetGameplayInputEnabled`, which freezes normal controller updates during the configured pause. Use a dedicated sequence or cutscene system for longer authored performances that need camera animation, UI, dialogue, or player repositioning.
- In `SideScroll2D`, camera look rotation is skipped. The 2D Cinemachine virtual camera should be driven through `PlayerMovementModeController` camera priorities, with `LookAt = None`, `Aim = Do Nothing`, and a fixed side-view or fixed angled 2D framing.
- The side-scroll movement axis is configured by `PlayerMovementModeController.Side Scroll Right Direction` and projected onto the plane perpendicular to `GravitySystem.Up`.

## Gravity System

### Purpose

The gravity system changes the global gravity direction at configured interactive terminals. It supports the six axis-aligned directions, rotates the player into the new gravity frame, updates the third-person camera and movement frame, and applies the same gravity to dynamic Rigidbody objects.

The six orthogonal gravity directions are:

| Direction | Vector | Resulting walking surface |
| --- | --- | --- |
| `NegativeY` | `(0, -1, 0)` | Normal floor |
| `PositiveY` | `(0, 1, 0)` | Ceiling |
| `NegativeX` | `(-1, 0, 0)` | Left wall |
| `PositiveX` | `(1, 0, 0)` | Right wall |
| `NegativeZ` | `(0, 0, -1)` | Back wall |
| `PositiveZ` | `(0, 0, 1)` | Front wall |

Each `GravityChangePoint` has its own allowed-direction list. A level can therefore expose only four directions even though the underlying system supports all six.

### Main Scripts

- `Assets/Scipts/GravitySystem.cs`
  - Contains `GravitySystem`, `GravityDirection`, and `GravityDirectionUtility`.
  - Owns the authoritative global down direction and gravity magnitude.
  - Applies `Physics.gravity`.
  - Exposes static `Down` and `Up` properties for gravity-aware systems.
  - Raises `GravityChanged(previousDown, currentDown)` after a successful change.
  - Creates a camera-world-up transform and assigns it to active Cinemachine brains so camera roll follows the gravity frame.
  - Ensures the transition controller and a direction-selection UI exist. If no UI is assigned, a functional runtime UI is generated.

- `Assets/Scipts/Gravity/GravityChangePoint.cs`
  - Configures one usable gravity terminal.
  - Stores the allowed directions, optional local-space interpretation, presentation anchor, transition timings, landing layers, and maximum drop distance.
  - Uses a configured presentation anchor when available. Otherwise the player is lifted along the current up direction by `Fallback Lift Distance`.

- `Assets/Scipts/Gravity/GravityTransitionController.cs`
  - Runs the transition state machine.
  - Locks normal player control and interaction during the sequence.
  - Moves and rotates the player while the `CharacterController` is temporarily disabled.
  - Validates that a landing surface exists before committing the selected gravity.
  - Applies the new gravity only after the rotation animation finishes.
  - Moves the player along the new down direction until the ground probe reaches a valid surface.
  - Restores the original position, rotation, gravity, cursor, and controls if a required landing surface is not found.

- `Assets/Scipts/Gravity/GravityDirectionSelectionUI.cs`
  - Creates one clickable button for every currently available direction.
  - Places the buttons radially around the center of the screen.
  - Uses a configured button prefab and container when provided.
  - Generates a default screen-space Canvas and TMP buttons at runtime when UI references are absent.
  - Uses its assigned `Direction Font`, falling back to the TMP project default. The project default is `SourceHanSansSC-VF SDF` so the built-in Chinese labels render correctly.
  - Requires an active Unity `EventSystem` in the scene for pointer clicks.

- `Assets/Scipts/Gravity/GravityAffectedRigidbody.cs`
  - Optional component for non-kinematic Rigidbody objects that must react immediately.
  - Wakes the Rigidbody when the gravity direction changes.
  - Rigidbody objects without this component still use `Physics.gravity`, but a sleeping body may wait for another physics event before moving.

- `Assets/Scipts/Interaction/GravityChangeInteractionHandler.cs`
  - Connects the existing interaction system to `GravityChangePoint`.

### Coordinate Model

- `GravitySystem.Down` is the normalized direction in which objects fall.
- `GravitySystem.Up` is `-Down` and defines the player's local standing direction.
- The global gravity vector is `Down * GravityMagnitude`.
- Static level geometry is not physically rotated.
- The player, camera, ground probes, footsteps, and dynamic objects respond to the new gravity, producing the visual effect of walking on another wall.
- The third-person controller keeps vertical velocity as a signed speed along `Up`. Jump velocity is positive; gravity acceleration is negative.
- Camera-relative movement is calculated by projecting the camera forward vector onto the plane perpendicular to `Up`.
- Cinemachine uses the generated gravity-up transform as its world-up override, so walls and ceilings become the new visual horizon.
- Player facing uses `Quaternion.LookRotation(moveDirection, Up)`.

### Transition State Machine

```text
Idle
`-- interaction succeeds
    `-- Lifting
        `-- Selecting
            |-- no valid landing surface --> Restoring --> Idle
            `-- Rotating
                `-- ApplyingGravity
                    `-- Dropping
                        `-- Idle
```

Detailed runtime flow:

1. The player presses `F` while a `GravityChange` interactable is selected.
2. `GravityChangeInteractionHandler` finds the target `GravityChangePoint`.
3. `GravityTransitionController` rejects the request if another transition is already active, the gravity manager is missing, the player lacks its required controllers, or no direction is available.
4. The controller records the original player transform, gravity, `CharacterController` state, and cursor state.
5. Player movement, jump, camera input, and nearby interaction scanning are disabled.
6. The `CharacterController` is disabled and the player is eased to the configured presentation anchor or fallback lifted position.
7. The direction UI displays the configured choices, excluding the current direction when `Hide Current Direction` is enabled.
8. The cursor is unlocked and made visible while the player chooses.
9. The selected direction is converted to world space. When `Directions Are Local` is enabled, the terminal transform converts the configured axis.
10. If `Require Landing Surface` is enabled, a sphere cast checks for ground within `Maximum Drop Distance`. An invalid choice restores the original state without changing gravity.
11. The player rotates until its local up axis matches the inverse of the selected gravity direction.
12. Old vertical velocity is cleared and `GravitySystem` commits the new direction.
13. The `CharacterController` is restored and moves the player along the new down direction at `Drop Speed`.
14. A capsule-bottom sphere probe stops the drop at a collider in `Ground Layers`.
15. Normal movement, camera control, interaction, and the original cursor mode are restored.

### Scene Setup

1. Add one `GravitySystem` component to an active scene object.
   - `Initial Direction`: gravity used when the scene starts.
   - `Gravity Magnitude`: acceleration shared by the player and `Physics.gravity`.
   - `Apply On Awake`: normally enabled.
2. Ensure the scene contains an active `EventSystem`.
3. Create a gravity terminal with a Collider.
4. Add `GravityChangePoint` to the terminal or its target object.
5. Add `Interactable` to the usable terminal object and configure:
   - `Interaction Type = GravityChange`
   - `Target = object containing GravityChangePoint`
   - Set a suitable prompt, interaction range, and line-of-sight rule.
6. Configure `Allowed Directions` on the point.
   - Add only the directions that are valid for this terminal.
   - Use custom `Display Name` values when the default world-axis labels are unsuitable.
   - Enable `Directions Are Local` when the choices should rotate with the terminal.
7. Optionally create a child transform at the desired transition position and assign it as `Presentation Anchor`.
8. Set `Ground Layers` to the same walkable level layers used by the player.
9. Set `Maximum Drop Distance` high enough to reach the destination wall, but low enough to reject unintended distant geometry.
10. Optionally assign a custom `GravityDirectionSelectionUI` and button prefab to the generated `GravityTransitionController`. Without one, the system builds a default radial UI.

The existing `Playground` scene already contains the former placeholder `GravitySystem` object. Its preserved script reference now initializes the implemented global gravity service at runtime.

### GravityChangePoint Configuration

- `Directions Are Local`
  - Disabled: direction axes are world-space axes.
  - Enabled: axes are transformed by the terminal rotation.
- `Hide Current Direction`
  - Removes the current gravity direction from the selector.
- `Allowed Directions`
  - Per-terminal list of choices.
  - Duplicate entries should be avoided.
- `Presentation Anchor`
  - Exact world position used while displaying the selector.
  - Place it in open space and frame it with the existing follow camera.
- `Fallback Lift Distance`
  - Used only when no presentation anchor is assigned.
- `Lift Duration`
  - Time used both to lift and to restore after a failed landing validation.
- `Rotation Duration`
  - Player rotation transition time.
- `Drop Speed`
  - Constant controlled descent speed after gravity is committed.
- `Ground Layers`
  - Colliders accepted as destination ground.
- `Maximum Drop Distance`
  - Landing validation and descent safety limit.
- `Require Landing Surface`
  - When enabled, prevents committing a direction with no detected destination.

### Integration With Existing Systems

- `ThirdPersonController`
  - Reads `GravitySystem.Up/Down` for all movement-frame operations.
  - Uses `GravityMagnitude` for jump and fall acceleration.
  - Resets its previous vertical velocity when a transition commits.
- `FootstepSurfaceResolver`
  - Starts its ray above the player along the current `Up` and casts along `Down`.
- Moving platforms
  - Platform delta movement remains a world-space vector.
  - The platform-detection sphere cast follows the current `Down`.
- Dynamic Rigidbody objects
  - Receive the direction through `Physics.gravity`.
  - Add `GravityAffectedRigidbody` when sleeping objects must wake immediately.
- Interaction UI
  - `PlayerInteractor.SetInteractionEnabled(false)` clears the current focus while the gravity selector is active, preventing simultaneous interactions.

### Limitations and Level Requirements

- The configured direction enum is limited to six axis-aligned choices. The manager can store a normalized arbitrary vector, but the terminal inspector intentionally exposes orthogonal directions only.
- Gravity is global. The current implementation does not support different gravity fields for different characters or regions.
- Static geometry does not rotate or move.
- Every exposed direction should have a walkable collider in the terminal's configured ground layers.
- A presentation anchor must not be inside solid geometry.
- The default UI is functional placeholder presentation. Production art should assign a styled button prefab and Canvas hierarchy.
- Terrain surface material lookup still uses terrain X/Z alphamaps. Terrain is therefore most suitable for normal `NegativeY` gravity; mesh colliders are recommended for walls and ceilings that need distinct footstep surfaces.
- The transition currently uses procedural transform easing rather than a authored humanoid animation clip.
- Saving the active gravity direction between sessions is not currently implemented.

### Extension Rules

- Gravity-aware gameplay code must use `GravitySystem.Up/Down`; do not add new world-Y ground assumptions.
- Add new terminal behavior through `GravityChangePoint` or the transition controller rather than `Interactable`.
- Keep player control locked for the full transition so normal movement and transition movement cannot both call `CharacterController.Move`.
- When adding arbitrary-angle gravity, review camera pitch, capsule alignment, navigation, animation IK, and direction UI projection together.
