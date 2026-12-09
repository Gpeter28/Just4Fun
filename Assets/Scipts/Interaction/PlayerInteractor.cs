using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Just4Fun.Interaction
{
    public readonly struct InteractionCandidate
    {
        public InteractionCandidate(IInteractable interactable, float distance)
        {
            Interactable = interactable;
            Distance = distance;
        }

        public IInteractable Interactable { get; }

        public float Distance { get; }
    }

    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private Transform interactionOrigin;
        [SerializeField] private float searchRadius = 3f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private LayerMask lineOfSightBlockingLayers = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;
        [FormerlySerializedAs("maxDetectedColliders")]
        [SerializeField] private int initialDetectionCapacity = 16;

        [Header("Sorting")]
        [Tooltip("Interactables within this distance of a group's nearest item are sorted by Order.")]
        [SerializeField] private float distanceOrderTolerance = 0.5f;

        public event Action<IInteractable> FocusedInteractableChanged;

        private static readonly IComparer<InteractionCandidate> DistanceComparerInstance = new DistanceComparer();
        private static readonly IComparer<InteractionCandidate> OrderComparerInstance = new OrderComparer();

        private Collider[] detectedColliders;
        private readonly HashSet<IInteractable> uniqueInteractables = new HashSet<IInteractable>();
        private readonly List<InteractionCandidate> interactionCandidates = new List<InteractionCandidate>();
        private IInteractable currentInteractable;
        private int selectedIndex = -1;
        private bool interactionEnabled = true;
        private int interactionResumeFrame;

        public IInteractable CurrentInteractable => currentInteractable;

        public IReadOnlyList<InteractionCandidate> InteractionCandidates => interactionCandidates;

        public int SelectedIndex => selectedIndex;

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
            initialDetectionCapacity = Mathf.Max(1, initialDetectionCapacity);
            distanceOrderTolerance = Mathf.Max(0f, distanceOrderTolerance);
        }

        private void Update()
        {
            if (!interactionEnabled)
            {
                return;
            }

            if (Time.frameCount < interactionResumeFrame)
            {
                return;
            }

            IInteractable previousSelection = currentInteractable;
            RefreshInteractionCandidates();
            RestoreSelection(previousSelection);

            int selectionDelta = ReadSelectionDelta();
            if (selectionDelta != 0)
            {
                MoveSelection(selectionDelta);
            }

            if (WasInteractPressed() && currentInteractable != null)
            {
                currentInteractable.Interact(gameObject);
                if (!interactionEnabled)
                {
                    return;
                }

                previousSelection = currentInteractable;
                RefreshInteractionCandidates();
                RestoreSelection(previousSelection);
            }
        }

        public void SetInteractionEnabled(bool value)
        {
            if (interactionEnabled == value)
            {
                return;
            }

            interactionEnabled = value;
            if (!interactionEnabled)
            {
                interactionCandidates.Clear();
                uniqueInteractables.Clear();
                SetSelectedIndex(-1);
            }
            else
            {
                interactionResumeFrame = Time.frameCount + 1;
            }
        }

        private void RefreshInteractionCandidates()
        {
            ResizeDetectionBuffer();
            interactionCandidates.Clear();
            uniqueInteractables.Clear();

            Vector3 originPosition = Origin.position;
            int hitCount = DetectColliders(originPosition);

            for (int i = 0; i < hitCount; i++)
            {
                Collider detectedCollider = detectedColliders[i];
                if (detectedCollider == null)
                {
                    continue;
                }

                IInteractable interactable = detectedCollider.GetComponentInParent<IInteractable>();
                if (interactable == null ||
                    !uniqueInteractables.Add(interactable) ||
                    !interactable.CanInteract(gameObject))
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

                interactionCandidates.Add(new InteractionCandidate(interactable, Mathf.Sqrt(distanceSqr)));
            }

            SortInteractionCandidates();
        }

        private int DetectColliders(Vector3 originPosition)
        {
            while (true)
            {
                int hitCount = Physics.OverlapSphereNonAlloc(
                    originPosition,
                    searchRadius,
                    detectedColliders,
                    interactableLayers,
                    triggerInteraction);

                if (hitCount < detectedColliders.Length)
                {
                    return hitCount;
                }

                Array.Resize(ref detectedColliders, detectedColliders.Length * 2);
            }
        }

        private void SortInteractionCandidates()
        {
            interactionCandidates.Sort(DistanceComparerInstance);

            int groupStart = 0;
            while (groupStart < interactionCandidates.Count)
            {
                float groupDistance = interactionCandidates[groupStart].Distance;
                int groupEnd = groupStart + 1;

                while (groupEnd < interactionCandidates.Count &&
                       interactionCandidates[groupEnd].Distance - groupDistance <= distanceOrderTolerance)
                {
                    groupEnd++;
                }

                int groupCount = groupEnd - groupStart;
                if (groupCount > 1)
                {
                    interactionCandidates.Sort(groupStart, groupCount, OrderComparerInstance);
                }

                groupStart = groupEnd;
            }
        }

        private void RestoreSelection(IInteractable previousSelection)
        {
            if (interactionCandidates.Count == 0)
            {
                SetSelectedIndex(-1);
                return;
            }

            if (previousSelection != null)
            {
                for (int i = 0; i < interactionCandidates.Count; i++)
                {
                    if (ReferenceEquals(interactionCandidates[i].Interactable, previousSelection))
                    {
                        SetSelectedIndex(i);
                        return;
                    }
                }
            }

            SetSelectedIndex(0);
        }

        private void MoveSelection(int delta)
        {
            if (interactionCandidates.Count <= 1)
            {
                return;
            }

            SetSelectedIndex(Mathf.Clamp(selectedIndex + delta, 0, interactionCandidates.Count - 1));
        }

        private void SetSelectedIndex(int nextIndex)
        {
            int validIndex = interactionCandidates.Count > 0
                ? Mathf.Clamp(nextIndex, 0, interactionCandidates.Count - 1)
                : -1;

            selectedIndex = validIndex;
            IInteractable nextInteractable = validIndex >= 0
                ? interactionCandidates[validIndex].Interactable
                : null;
            SetCurrentInteractable(nextInteractable);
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
            if (detectedColliders == null)
            {
                detectedColliders = new Collider[initialDetectionCapacity];
            }
            else if (detectedColliders.Length < initialDetectionCapacity)
            {
                Array.Resize(ref detectedColliders, initialDetectionCapacity);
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

        private static int ReadSelectionDelta()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null)
            {
                return 0;
            }

            float scrollY = Mouse.current.scroll.ReadValue().y;
#else
            float scrollY = Input.mouseScrollDelta.y;
#endif
            if (scrollY > 0.01f)
            {
                return -1;
            }

            return scrollY < -0.01f ? 1 : 0;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(Origin.position, searchRadius);
        }

        private sealed class DistanceComparer : IComparer<InteractionCandidate>
        {
            public int Compare(InteractionCandidate x, InteractionCandidate y)
            {
                int distanceComparison = x.Distance.CompareTo(y.Distance);
                return distanceComparison != 0
                    ? distanceComparison
                    : CompareInstanceIds(x.Interactable, y.Interactable);
            }
        }

        private sealed class OrderComparer : IComparer<InteractionCandidate>
        {
            public int Compare(InteractionCandidate x, InteractionCandidate y)
            {
                int orderComparison = x.Interactable.Order.CompareTo(y.Interactable.Order);
                if (orderComparison != 0)
                {
                    return orderComparison;
                }

                int distanceComparison = x.Distance.CompareTo(y.Distance);
                return distanceComparison != 0
                    ? distanceComparison
                    : CompareInstanceIds(x.Interactable, y.Interactable);
            }
        }

        private static int CompareInstanceIds(IInteractable x, IInteractable y)
        {
            Component xComponent = x as Component;
            Component yComponent = y as Component;
            int xId = xComponent != null ? xComponent.GetHashCode() : 0;
            int yId = yComponent != null ? yComponent.GetHashCode() : 0;
            return xId.CompareTo(yId);
        }
    }
}
