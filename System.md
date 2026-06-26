# Game Systems

This document describes the gameplay systems currently present in the project, how to use them, and how their logic is organized. Update this file whenever a system is added, removed, or meaningfully changed.

## Project Conventions

- Runtime gameplay code is written in C#.
- Current gameplay scripts are primarily under `Assets/Scipts`.
- The project uses Unity Starter Assets and the Unity Input System.

## Interaction System

### Purpose

The interaction system lets the player press `F` near configured objects to trigger gameplay behavior such as moving an elevator or picking up an item.

### Main Scripts

- `Assets/Scipts/Interaction/PlayerInteractor.cs`
  - Attach this to the player.
  - Detects nearby interactables with `Physics.OverlapSphereNonAlloc`.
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
  - Optionally uses `CanvasGroup` to show or hide the whole prompt object.

- `Assets/Scipts/Interaction/InteractionType.cs`
  - Defines the interaction enum.
  - Current values: `None`, `Elevator`, `Pickup`, `Door`, `Dialogue`.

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

### Scene Setup

1. Add `PlayerInteractor` to the player object.
2. Add one scene object named `InteractionManager` and attach `InteractionManager`.
3. Add `Interactable` to each object that can be used.
4. Configure the interactable:
   - `Interaction Type`: the behavior category, such as `Elevator` or `Pickup`.
   - `Interaction Id`: stable id for this specific interaction, such as `elevator_main_01`.
   - `Target`: the object the handler should act on. If empty, the interactable object is used.
   - `Prompt Text`: text shown by the prompt UI.
   - `Interaction Range`: maximum usable distance.
   - `Require Line Of Sight`: whether the player must have a clear ray to the object.
   - `Can Interact Once`: whether successful interaction disables future interactions.

### Prompt UI Setup

1. Create a Canvas.
2. Add a TextMeshPro text object under the Canvas.
3. Add `InteractionPromptUI` to the prompt root or text object.
4. Assign:
   - `Player Interactor`: the player component.
   - `Prompt Text`: the TMP text component.
   - `Canvas Group`: optional, recommended for hiding the whole prompt group.
   - `Prompt Format`: for example `{0}` or `[F] {0}`.

### Runtime Flow

1. `PlayerInteractor` scans nearby colliders.
2. It selects the nearest usable `IInteractable` within range.
3. `InteractionPromptUI` displays that interactable's prompt text.
4. When the player presses `F`, `PlayerInteractor` calls `Interactable.Interact`.
5. `Interactable` creates an `InteractionContext`.
6. `InteractionManager.TryHandle` dispatches the context by `InteractionType`.
7. The matching handler performs the behavior.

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

### Notes

- `StarterAssetsInputs` stores movement, look, jump, and sprint state from the Input System.
- The interaction system currently does not add an input action mapping. It reads `Keyboard.current.fKey` directly.
- `ThirdPersonController` has local modifications for moving platform support and footstep integration.

## Gravity System

### Purpose

`GravitySystem` currently exists as a placeholder script and has no runtime logic.

### Main Script

- `Assets/Scipts/GravitySystem.cs`

### Notes

- Update this section when gravity gameplay behavior is implemented or the placeholder is removed.
