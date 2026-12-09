using System.Collections;
using System.Collections.Generic;
using Just4Fun.Interaction;
using Just4Fun.Utils;
using StarterAssets;
using UnityEngine;

namespace Just4Fun.Gravity
{
    public enum GravityTransitionState
    {
        Idle,
        Lifting,
        Selecting,
        Rotating,
        ApplyingGravity,
        Dropping,
        Restoring
    }

    public sealed class GravityTransitionController : MonoBehaviour
    {
        [SerializeField] private GravityDirectionSelectionUI selectionUI;
        [SerializeField, Min(0.01f)] private float groundProbeDistance = 0.12f;

        public static GravityTransitionController Instance { get; private set; }

        public GravityTransitionState State { get; private set; }
        public bool IsBusy => State != GravityTransitionState.Idle;

        private readonly List<GravityDirectionOption> availableOptions = new List<GravityDirectionOption>();
        private GravityChangePoint activePoint;
        private GameObject activePlayer;
        private ThirdPersonController playerController;
        private CharacterController characterController;
        private PlayerInteractor playerInteractor;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 originalGravityDown;
        private bool originalCharacterControllerEnabled;
        private CursorLockMode originalCursorLockMode;
        private bool originalCursorVisible;
        private GravityDirectionOption selectedOption;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                DebugLogger.UnityWarning($"Multiple {nameof(GravityTransitionController)} instances found. Disabling {name}.", this);
                enabled = false;
                return;
            }

            Instance = this;
            if (selectionUI == null)
            {
                selectionUI = GetComponent<GravityDirectionSelectionUI>();
            }
            State = GravityTransitionState.Idle;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool Begin(GravityChangePoint point, GameObject player)
        {
            if (IsBusy || point == null || player == null)
            {
                return false;
            }

            if (GravitySystem.Instance == null)
            {
                DebugLogger.UnityWarning($"No {nameof(GravitySystem)} exists in the scene.", point);
                return false;
            }

            if (selectionUI == null || !selectionUI.IsConfigured)
            {
                DebugLogger.UnityWarning("Gravity direction selection UI is not configured.", this);
                return false;
            }

            ThirdPersonController controller = player.GetComponent<ThirdPersonController>();
            CharacterController character = player.GetComponent<CharacterController>();
            if (controller == null || character == null)
            {
                DebugLogger.UnityWarning("Gravity transitions require a ThirdPersonController and CharacterController.", player);
                return false;
            }

            activePoint = point;
            activePlayer = player;
            playerController = controller;
            characterController = character;
            playerInteractor = player.GetComponent<PlayerInteractor>();
            originalPosition = player.transform.position;
            originalRotation = player.transform.rotation;
            originalGravityDown = GravitySystem.Down;
            originalCharacterControllerEnabled = character.enabled;
            originalCursorLockMode = Cursor.lockState;
            originalCursorVisible = Cursor.visible;

            BuildAvailableOptions();
            if (availableOptions.Count == 0)
            {
                DebugLogger.UnityWarning("This gravity change point has no selectable directions.", point);
                ClearActiveTransition();
                return false;
            }

            StartCoroutine(RunTransition());
            return true;
        }

        public void SetSelectionUI(GravityDirectionSelectionUI value)
        {
            selectionUI = value;
        }

        private IEnumerator RunTransition()
        {
            LockPlayer();

            State = GravityTransitionState.Lifting;
            Vector3 liftStart = activePlayer.transform.position;
            Vector3 liftTarget = activePoint.ResolvePresentationPosition(activePlayer.transform);
            yield return MovePlayer(liftStart, liftTarget, activePoint.LiftDuration);

            State = GravityTransitionState.Selecting;
            selectedOption = null;
            selectionUI.Show(availableOptions, SelectDirection);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            while (selectedOption == null)
            {
                yield return null;
            }

            selectionUI.Hide();
            Cursor.lockState = originalCursorLockMode;
            Cursor.visible = originalCursorVisible;

            Vector3 targetDown = activePoint.ResolveDown(selectedOption.Direction);
            Quaternion rotationStart = activePlayer.transform.rotation;
            Quaternion rotationTarget = Quaternion.FromToRotation(activePlayer.transform.up, -targetDown) * rotationStart;
            if (activePoint.RequireLandingSurface && !HasLandingSurface(targetDown, rotationTarget))
            {
                DebugLogger.UnityWarning(
                    $"No landing surface found for {selectedOption.DisplayName}. Restoring the player.",
                    activePoint);
                yield return RestoreOriginalState();
                yield break;
            }

            State = GravityTransitionState.Rotating;
            yield return RotatePlayer(rotationStart, rotationTarget, activePoint.RotationDuration);

            State = GravityTransitionState.ApplyingGravity;
            playerController.ResetGravityVelocity();
            GravitySystem.Instance.SetGravityDown(targetDown);

            State = GravityTransitionState.Dropping;
            characterController.enabled = originalCharacterControllerEnabled;
            yield return DropPlayer(targetDown);

            FinishTransition();
        }

        private void BuildAvailableOptions()
        {
            availableOptions.Clear();
            IReadOnlyList<GravityDirectionOption> configured = activePoint.AllowedDirections;
            if (configured == null)
            {
                return;
            }

            for (int i = 0; i < configured.Count; i++)
            {
                GravityDirectionOption option = configured[i];
                if (option == null)
                {
                    continue;
                }

                Vector3 optionDown = activePoint.ResolveDown(option.Direction);
                if (activePoint.HideCurrentDirection &&
                    Vector3.Dot(optionDown, GravitySystem.Down) > 0.9999f)
                {
                    continue;
                }

                availableOptions.Add(option);
            }
        }

        private void LockPlayer()
        {
            playerController.SetGameplayInputEnabled(false);
            if (playerInteractor != null)
            {
                playerInteractor.SetInteractionEnabled(false);
            }

            characterController.enabled = false;
        }

        private IEnumerator MovePlayer(Vector3 from, Vector3 to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = SmoothStep01(elapsed / duration);
                activePlayer.transform.position = Vector3.LerpUnclamped(from, to, t);
                yield return null;
            }

            activePlayer.transform.position = to;
        }

        private IEnumerator RotatePlayer(Quaternion from, Quaternion to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = SmoothStep01(elapsed / duration);
                activePlayer.transform.rotation = Quaternion.SlerpUnclamped(from, to, t);
                yield return null;
            }

            activePlayer.transform.rotation = to;
        }

        private IEnumerator DropPlayer(Vector3 down)
        {
            float travelled = 0f;
            while (travelled < activePoint.MaximumDropDistance)
            {
                if (IsGroundImmediatelyBelow(down))
                {
                    yield break;
                }

                float distance = Mathf.Min(activePoint.DropSpeed * Time.deltaTime,
                    activePoint.MaximumDropDistance - travelled);
                characterController.Move(down * distance);
                travelled += distance;
                yield return null;
            }

            DebugLogger.UnityWarning("Gravity transition reached its maximum drop distance.", activePoint);
        }

        private bool HasLandingSurface(Vector3 down, Quaternion targetRotation)
        {
            GetPlayerCapsule(targetRotation, out Vector3 bottom, out _, out float radius);
            return Physics.SphereCast(
                bottom - down * groundProbeDistance,
                radius * 0.9f,
                down,
                out _,
                activePoint.MaximumDropDistance + groundProbeDistance,
                activePoint.GroundLayers,
                QueryTriggerInteraction.Ignore);
        }

        private bool IsGroundImmediatelyBelow(Vector3 down)
        {
            GetPlayerCapsule(activePlayer.transform.rotation, out Vector3 bottom, out _, out float radius);
            float probeRadius = radius * 0.9f;
            if (Physics.CheckSphere(
                    bottom,
                    probeRadius,
                    activePoint.GroundLayers,
                    QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            return Physics.SphereCast(
                bottom - down * groundProbeDistance,
                probeRadius,
                down,
                out _,
                groundProbeDistance * 2f,
                activePoint.GroundLayers,
                QueryTriggerInteraction.Ignore);
        }

        private void GetPlayerCapsule(
            Quaternion playerRotation,
            out Vector3 bottom,
            out Vector3 top,
            out float radius)
        {
            Vector3 up = playerRotation * Vector3.up;
            Vector3 center = activePlayer.transform.position + playerRotation * characterController.center;
            radius = characterController.radius;
            float halfSegment = Mathf.Max(0f, characterController.height * 0.5f - radius);
            bottom = center - up * halfSegment;
            top = center + up * halfSegment;
        }

        private IEnumerator RestoreOriginalState()
        {
            State = GravityTransitionState.Restoring;
            Quaternion rotationStart = activePlayer.transform.rotation;
            yield return RotatePlayer(rotationStart, originalRotation, activePoint.RotationDuration);
            yield return MovePlayer(activePlayer.transform.position, originalPosition, activePoint.LiftDuration);

            if (GravitySystem.Instance != null)
            {
                GravitySystem.Instance.SetGravityDown(originalGravityDown);
            }

            FinishTransition();
        }

        private void SelectDirection(GravityDirectionOption option)
        {
            if (State == GravityTransitionState.Selecting)
            {
                selectedOption = option;
            }
        }

        private void FinishTransition()
        {
            selectionUI.Hide();
            characterController.enabled = originalCharacterControllerEnabled;
            playerController.ResetGravityVelocity();
            playerController.SetGameplayInputEnabled(true);

            if (playerInteractor != null)
            {
                playerInteractor.SetInteractionEnabled(true);
            }

            Cursor.lockState = originalCursorLockMode;
            Cursor.visible = originalCursorVisible;
            ClearActiveTransition();
        }

        private void ClearActiveTransition()
        {
            State = GravityTransitionState.Idle;
            activePoint = null;
            activePlayer = null;
            playerController = null;
            characterController = null;
            playerInteractor = null;
            selectedOption = null;
            availableOptions.Clear();
        }

        private static float SmoothStep01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
