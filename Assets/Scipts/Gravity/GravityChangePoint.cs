using System;
using System.Collections.Generic;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Gravity
{
    [Serializable]
    public sealed class GravityDirectionOption
    {
        [SerializeField] private GravityDirection direction = GravityDirection.NegativeY;
        [SerializeField] private string displayName;

        public GravityDirectionOption()
        {
        }

        public GravityDirectionOption(GravityDirection direction)
        {
            this.direction = direction;
        }

        public GravityDirection Direction => direction;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName)
            ? direction.ToDisplayName()
            : displayName;
    }

    public sealed class GravityChangePoint : MonoBehaviour
    {
        [Header("Directions")]
        [SerializeField] private bool directionsAreLocal;
        [SerializeField] private bool hideCurrentDirection = true;
        [SerializeField] private List<GravityDirectionOption> allowedDirections = new List<GravityDirectionOption>();

        [Header("Presentation")]
        [Tooltip("Optional exact position used while the direction selector is open.")]
        [SerializeField] private Transform presentationAnchor;
        [SerializeField, Min(0f)] private float fallbackLiftDistance = 1.5f;
        [SerializeField, Min(0.01f)] private float liftDuration = 0.6f;
        [SerializeField, Min(0.01f)] private float rotationDuration = 0.75f;
        [SerializeField, Min(0.01f)] private float dropSpeed = 3f;

        [Header("Landing")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(0.1f)] private float maximumDropDistance = 30f;
        [SerializeField] private bool requireLandingSurface = true;

        public IReadOnlyList<GravityDirectionOption> AllowedDirections => allowedDirections;
        public bool HideCurrentDirection => hideCurrentDirection;
        public Transform PresentationAnchor => presentationAnchor;
        public float FallbackLiftDistance => fallbackLiftDistance;
        public float LiftDuration => liftDuration;
        public float RotationDuration => rotationDuration;
        public float DropSpeed => dropSpeed;
        public LayerMask GroundLayers => groundLayers;
        public float MaximumDropDistance => maximumDropDistance;
        public bool RequireLandingSurface => requireLandingSurface;

        public bool Begin(GameObject player)
        {
            if (player == null)
            {
                return false;
            }

            GravityTransitionController controller = GravityTransitionController.Instance;
            if (controller == null)
            {
                DebugLogger.UnityWarning($"No {nameof(GravityTransitionController)} exists in the scene.", this);
                return false;
            }

            return controller.Begin(this, player);
        }

        public Vector3 ResolveDown(GravityDirection direction)
        {
            Vector3 down = direction.ToVector();
            return directionsAreLocal ? transform.TransformDirection(down).normalized : down;
        }

        public Vector3 ResolvePresentationPosition(Transform player)
        {
            return presentationAnchor != null
                ? presentationAnchor.position
                : player.position + GravitySystem.Up * fallbackLiftDistance;
        }

        private void Reset()
        {
            allowedDirections = new List<GravityDirectionOption>
            {
                new GravityDirectionOption(GravityDirection.NegativeY),
                new GravityDirectionOption(GravityDirection.PositiveY),
                new GravityDirectionOption(GravityDirection.NegativeX),
                new GravityDirectionOption(GravityDirection.PositiveX),
                new GravityDirectionOption(GravityDirection.NegativeZ),
                new GravityDirectionOption(GravityDirection.PositiveZ)
            };
        }

        private void OnValidate()
        {
            fallbackLiftDistance = Mathf.Max(0f, fallbackLiftDistance);
            liftDuration = Mathf.Max(0.01f, liftDuration);
            rotationDuration = Mathf.Max(0.01f, rotationDuration);
            dropSpeed = Mathf.Max(0.01f, dropSpeed);
            maximumDropDistance = Mathf.Max(0.1f, maximumDropDistance);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 position = presentationAnchor != null
                ? presentationAnchor.position
                : transform.position + Vector3.up * fallbackLiftDistance;

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(position, 0.2f);

            if (allowedDirections == null)
            {
                return;
            }

            for (int i = 0; i < allowedDirections.Count; i++)
            {
                GravityDirectionOption option = allowedDirections[i];
                if (option == null)
                {
                    continue;
                }

                Vector3 down = ResolveDown(option.Direction);
                Gizmos.DrawLine(position, position + down);
            }
        }
    }
}
