using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Just4Fun.Interaction
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private Transform interactionOrigin;
        [SerializeField] private float searchRadius = 3f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private LayerMask lineOfSightBlockingLayers = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;
        [SerializeField] private int maxDetectedColliders = 16;

        public event Action<IInteractable> FocusedInteractableChanged;

        private Collider[] detectedColliders;
        private IInteractable currentInteractable;

        public IInteractable CurrentInteractable => currentInteractable;

        public bool HasFocusedInteractable => currentInteractable != null;

        public string CurrentPromptText => currentInteractable != null ? currentInteractable.PromptText : string.Empty;

        private Transform Origin => interactionOrigin != null ? interactionOrigin : transform;

        private void Awake()
        {
            ResizeDetectionBuffer();
        }

        private void OnValidate()
        {
            searchRadius = Mathf.Max(0f, searchRadius);
            maxDetectedColliders = Mathf.Max(1, maxDetectedColliders);
        }

        private void Update()
        {
            SetCurrentInteractable(FindBestInteractable());

            if (WasInteractPressed() && currentInteractable != null)
            {
                currentInteractable.Interact(gameObject);
                SetCurrentInteractable(FindBestInteractable());
            }
        }

        private IInteractable FindBestInteractable()
        {
            ResizeDetectionBuffer();

            Vector3 originPosition = Origin.position;
            int hitCount = Physics.OverlapSphereNonAlloc(
                originPosition,
                searchRadius,
                detectedColliders,
                interactableLayers,
                triggerInteraction);

            IInteractable bestInteractable = null;
            float bestDistanceSqr = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider detectedCollider = detectedColliders[i];
                if (detectedCollider == null)
                {
                    continue;
                }

                IInteractable interactable = detectedCollider.GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract(gameObject))
                {
                    continue;
                }

                Vector3 targetPosition = interactable.InteractionTransform.position;
                float distanceSqr = (targetPosition - originPosition).sqrMagnitude;
                float allowedRange = Mathf.Min(searchRadius, interactable.InteractionRange);
                if (distanceSqr > allowedRange * allowedRange)
                {
                    continue;
                }

                if (interactable.RequiresLineOfSight && !HasLineOfSight(targetPosition, interactable))
                {
                    continue;
                }

                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    bestInteractable = interactable;
                }
            }

            return bestInteractable;
        }

        private bool HasLineOfSight(Vector3 targetPosition, IInteractable interactable)
        {
            Vector3 originPosition = Origin.position;
            Vector3 direction = targetPosition - originPosition;
            float distance = direction.magnitude;
            if (distance <= Mathf.Epsilon)
            {
                return true;
            }

            if (!Physics.Raycast(originPosition, direction / distance, out RaycastHit hit, distance, lineOfSightBlockingLayers, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            IInteractable hitInteractable = hit.collider.GetComponentInParent<IInteractable>();
            return ReferenceEquals(hitInteractable, interactable);
        }

        private void SetCurrentInteractable(IInteractable nextInteractable)
        {
            if (ReferenceEquals(currentInteractable, nextInteractable))
            {
                return;
            }

            currentInteractable = nextInteractable;
            FocusedInteractableChanged?.Invoke(currentInteractable);
        }

        private void ResizeDetectionBuffer()
        {
            if (detectedColliders == null || detectedColliders.Length != maxDetectedColliders)
            {
                detectedColliders = new Collider[maxDetectedColliders];
            }
        }

        private static bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(Origin.position, searchRadius);
        }
    }
}
