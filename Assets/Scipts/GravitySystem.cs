using System;

using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Gravity
{
    public enum GravityDirection
    {
        NegativeY = 0,
        PositiveY = 1,
        NegativeX = 2,
        PositiveX = 3,
        NegativeZ = 4,
        PositiveZ = 5
    }

    public static class GravityDirectionUtility
    {
        public static Vector3 ToVector(this GravityDirection direction)
        {
            switch (direction)
            {
                case GravityDirection.PositiveY:
                    return Vector3.up;
                case GravityDirection.NegativeX:
                    return Vector3.left;
                case GravityDirection.PositiveX:
                    return Vector3.right;
                case GravityDirection.NegativeZ:
                    return Vector3.back;
                case GravityDirection.PositiveZ:
                    return Vector3.forward;
                default:
                    return Vector3.down;
            }
        }

        public static string ToDisplayName(this GravityDirection direction)
        {
            switch (direction)
            {
                case GravityDirection.PositiveY:
                    return "+Y / 天花板";
                case GravityDirection.NegativeX:
                    return "-X / 左墙";
                case GravityDirection.PositiveX:
                    return "+X / 右墙";
                case GravityDirection.NegativeZ:
                    return "-Z / 后墙";
                case GravityDirection.PositiveZ:
                    return "+Z / 前墙";
                default:
                    return "-Y / 地板";
            }
        }
    }

    public sealed class GravitySystem : MonoBehaviour
    {
        [Header("Global Gravity")]
        [SerializeField] private GravityDirection initialDirection = GravityDirection.NegativeY;
        [SerializeField, Min(0.01f)] private float gravityMagnitude = 15f;
        [SerializeField] private bool applyOnAwake = true;

        public static GravitySystem Instance { get; private set; }

        public static Vector3 Down
        {
            get
            {
                if (Instance != null)
                {
                    return Instance.CurrentDown;
                }

                return Physics.gravity.sqrMagnitude > 0.0001f
                    ? Physics.gravity.normalized
                    : Vector3.down;
            }
        }

        public static Vector3 Up => -Down;

        public event Action<Vector3, Vector3> GravityChanged;

        public Vector3 CurrentDown { get; private set; } = Vector3.down;

        public float GravityMagnitude => gravityMagnitude;

        private Transform cameraWorldUp;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                DebugLogger.UnityWarning($"Multiple {nameof(GravitySystem)} instances found. Disabling {name}.", this);
                enabled = false;
                return;
            }

            Instance = this;
            CurrentDown = initialDirection.ToVector();
            if (applyOnAwake)
            {
                ApplyPhysicsGravity();
            }

            EnsureCameraWorldUp();
            EnsureTransitionServices();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            gravityMagnitude = Mathf.Max(0.01f, gravityMagnitude);
        }

        public bool SetDirection(GravityDirection direction, Transform reference = null)
        {
            Vector3 down = direction.ToVector();
            if (reference != null)
            {
                down = reference.TransformDirection(down);
            }

            return SetGravityDown(down);
        }

        public bool SetGravityDown(Vector3 down)
        {
            if (down.sqrMagnitude <= 0.0001f)
            {
                DebugLogger.UnityWarning("Gravity direction cannot be zero.", this);
                return false;
            }

            Vector3 normalizedDown = down.normalized;
            if (Vector3.Dot(CurrentDown, normalizedDown) > 0.9999f)
            {
                ApplyPhysicsGravity();
                return false;
            }

            Vector3 previousDown = CurrentDown;
            CurrentDown = normalizedDown;
            ApplyPhysicsGravity();
            GravityChanged?.Invoke(previousDown, CurrentDown);
            return true;
        }

        public Vector3 ProjectOnGravityPlane(Vector3 vector)
        {
            return Vector3.ProjectOnPlane(vector, CurrentDown);
        }

        private void ApplyPhysicsGravity()
        {
            Physics.gravity = CurrentDown * gravityMagnitude;
            if (cameraWorldUp != null)
            {
                cameraWorldUp.rotation = Quaternion.FromToRotation(Vector3.up, Up);
            }
        }

        private void EnsureCameraWorldUp()
        {
            GameObject upObject = new GameObject("Gravity Camera World Up");
            upObject.transform.SetParent(transform, false);
            cameraWorldUp = upObject.transform;
            cameraWorldUp.rotation = Quaternion.FromToRotation(Vector3.up, Up);

            Unity.Cinemachine.CinemachineBrain[] brains = FindObjectsByType<Unity.Cinemachine.CinemachineBrain>(FindObjectsInactive.Include);
            for (int i = 0; i < brains.Length; i++)
            {
                brains[i].WorldUpOverride = cameraWorldUp;
            }
        }

        private void EnsureTransitionServices()
        {
            GravityDirectionSelectionUI selectionUI = GetComponent<GravityDirectionSelectionUI>();
            if (selectionUI == null)
            {
                selectionUI = gameObject.AddComponent<GravityDirectionSelectionUI>();
            }

            GravityTransitionController transitionController = GetComponent<GravityTransitionController>();
            if (transitionController == null)
            {
                transitionController = gameObject.AddComponent<GravityTransitionController>();
            }

            transitionController.SetSelectionUI(selectionUI);
        }
    }
}
