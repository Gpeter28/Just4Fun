using UnityEngine;

namespace Just4Fun.Temporary.WallRun
{
    [CreateAssetMenu(fileName = "WallRunSettings", menuName = "Just4Fun/Temporary/Wall Run Settings")]
    public sealed class WallRunSettings : ScriptableObject
    {
        [Header("Detection")]
        [SerializeField] private LayerMask wallLayers = ~0;
        [SerializeField, Min(0.01f)] private float detectionDistance = 0.75f;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.15f;
        [SerializeField, Min(0f)] private float probeVerticalOffset = 0.45f;
        [SerializeField, Range(0f, 1f)] private float maximumWallUpDot = 0.35f;
        [SerializeField, Range(0f, 180f)] private float maximumNormalChangeAngle = 45f;

        [Header("Entry")]
        [SerializeField, Min(0f)] private float minimumEntrySpeed = 2f;
        [SerializeField, Min(0f)] private float maximumAwaySpeed = 1f;
        [SerializeField, Min(0f)] private float reacquireCooldown = 0.25f;

        [Header("Running")]
        [SerializeField, Min(0f)] private float runSpeed = 6f;
        [SerializeField, Min(0f)] private float runAcceleration = 20f;
        [SerializeField] private float wallRunVerticalSpeed;
        [SerializeField, Min(0f)] private float verticalSpeedChangeRate = 12f;
        [SerializeField, Min(0f)] private float wallStickSpeed = 1.5f;
        [SerializeField, Min(0.01f)] private float maximumRunDuration = 2f;

        [Header("Sliding")]
        [SerializeField, Min(0f)] private float slideAcceleration = 4f;
        [SerializeField, Min(0f)] private float maximumSlideSpeed = 3f;
        [SerializeField, Min(0f)] private float tangentialDeceleration = 10f;

        [Header("Wall Jump")]
        [SerializeField, Min(0f)] private float wallJumpAwaySpeed = 5f;
        [SerializeField, Min(0f)] private float wallJumpUpSpeed = 5f;
        [SerializeField, Range(0f, 1f)] private float wallJumpTangentRetention = 0.6f;

        public LayerMask WallLayers => wallLayers;
        public float DetectionDistance => detectionDistance;
        public float ProbeRadius => probeRadius;
        public float ProbeVerticalOffset => probeVerticalOffset;
        public float MaximumWallUpDot => maximumWallUpDot;
        public float MaximumNormalChangeAngle => maximumNormalChangeAngle;
        public float MinimumEntrySpeed => minimumEntrySpeed;
        public float MaximumAwaySpeed => maximumAwaySpeed;
        public float ReacquireCooldown => reacquireCooldown;
        public float RunSpeed => runSpeed;
        public float RunAcceleration => runAcceleration;
        public float WallRunVerticalSpeed => wallRunVerticalSpeed;
        public float VerticalSpeedChangeRate => verticalSpeedChangeRate;
        public float WallStickSpeed => wallStickSpeed;
        public float MaximumRunDuration => maximumRunDuration;
        public float SlideAcceleration => slideAcceleration;
        public float MaximumSlideSpeed => maximumSlideSpeed;
        public float TangentialDeceleration => tangentialDeceleration;
        public float WallJumpAwaySpeed => wallJumpAwaySpeed;
        public float WallJumpUpSpeed => wallJumpUpSpeed;
        public float WallJumpTangentRetention => wallJumpTangentRetention;

        private void OnValidate()
        {
            detectionDistance = Mathf.Max(0.01f, detectionDistance);
            probeRadius = Mathf.Max(0.01f, probeRadius);
            probeVerticalOffset = Mathf.Max(0f, probeVerticalOffset);
            minimumEntrySpeed = Mathf.Max(0f, minimumEntrySpeed);
            maximumAwaySpeed = Mathf.Max(0f, maximumAwaySpeed);
            reacquireCooldown = Mathf.Max(0f, reacquireCooldown);
            runSpeed = Mathf.Max(0f, runSpeed);
            runAcceleration = Mathf.Max(0f, runAcceleration);
            verticalSpeedChangeRate = Mathf.Max(0f, verticalSpeedChangeRate);
            wallStickSpeed = Mathf.Max(0f, wallStickSpeed);
            maximumRunDuration = Mathf.Max(0.01f, maximumRunDuration);
            slideAcceleration = Mathf.Max(0f, slideAcceleration);
            maximumSlideSpeed = Mathf.Max(0f, maximumSlideSpeed);
            tangentialDeceleration = Mathf.Max(0f, tangentialDeceleration);
            wallJumpAwaySpeed = Mathf.Max(0f, wallJumpAwaySpeed);
            wallJumpUpSpeed = Mathf.Max(0f, wallJumpUpSpeed);
        }
    }
}
