using UnityEngine;

namespace Just4Fun.Temporary.WallRun
{
    public enum WallRunDirectionPolicy
    {
        Both = 0,
        AlongPreferredDirection = 1,
        OppositePreferredDirection = 2
    }

    public sealed class WallRunnableSurface : MonoBehaviour
    {
        [SerializeField] private bool wallRunEnabled = true;
        [SerializeField] private bool allowWallJump = true;
        [SerializeField] private WallRunDirectionPolicy directionPolicy = WallRunDirectionPolicy.Both;
        [SerializeField] private Vector3 localPreferredDirection = Vector3.forward;
        [SerializeField] private float minimumEntrySpeedOverride = -1f;

        public bool WallRunEnabled => wallRunEnabled;
        public bool AllowWallJump => allowWallJump;
        public float MinimumEntrySpeedOverride => minimumEntrySpeedOverride;

        public Vector3 ResolveRunDirection(Vector3 playerUp, Vector3 wallNormal, Vector3 preferredDirection)
        {
            Vector3 tangent = Vector3.Cross(playerUp, wallNormal);
            if (tangent.sqrMagnitude <= 0.0001f)
            {
                return Vector3.zero;
            }

            tangent.Normalize();
            Vector3 authoredDirection = Vector3.ProjectOnPlane(
                transform.TransformDirection(localPreferredDirection),
                playerUp);

            if (authoredDirection.sqrMagnitude > 0.0001f &&
                Vector3.Dot(tangent, authoredDirection) < 0f)
            {
                tangent = -tangent;
            }

            switch (directionPolicy)
            {
                case WallRunDirectionPolicy.AlongPreferredDirection:
                    return tangent;
                case WallRunDirectionPolicy.OppositePreferredDirection:
                    return -tangent;
                default:
                    return Vector3.Dot(tangent, preferredDirection) >= 0f
                        ? tangent
                        : -tangent;
            }
        }

        private void OnValidate()
        {
            if (localPreferredDirection.sqrMagnitude <= 0.0001f)
            {
                localPreferredDirection = Vector3.forward;
            }
        }
    }
}
