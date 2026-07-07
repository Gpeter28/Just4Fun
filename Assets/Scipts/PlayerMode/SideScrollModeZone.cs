using UnityEngine;

namespace Just4Fun.PlayerMode
{
    public enum SideScrollModeZoneType
    {
        EnterOnly,
        Area,
        DirectionalGate
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class SideScrollModeZone : MonoBehaviour
    {
        [SerializeField] private SideScrollModeZoneType zoneType = SideScrollModeZoneType.EnterOnly;
        [SerializeField] private Vector3 gateRightDirection = Vector3.right;
        [SerializeField, Min(0f)] private float inputLockDuration;

        private void Reset()
        {
            Collider zoneCollider = GetComponent<Collider>();
            zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (zoneType == SideScrollModeZoneType.DirectionalGate)
            {
                return;
            }

            PlayerMovementModeController modeController = other.GetComponentInParent<PlayerMovementModeController>();
            if (modeController == null)
            {
                return;
            }

            modeController.SetSideScroll2D(inputLockDuration);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerMovementModeController modeController = other.GetComponentInParent<PlayerMovementModeController>();
            if (modeController == null)
            {
                return;
            }

            if (zoneType == SideScrollModeZoneType.Area)
            {
                modeController.SetThirdPerson3D(inputLockDuration);
                return;
            }

            if (zoneType == SideScrollModeZoneType.DirectionalGate)
            {
                Vector3 normalizedGateRight = gateRightDirection.normalized;
                if (normalizedGateRight.sqrMagnitude <= 0.0001f)
                {
                    normalizedGateRight = Vector3.right;
                }

                float exitSide = Vector3.Dot(other.transform.position - transform.position, normalizedGateRight);
                if (exitSide >= 0f)
                {
                    modeController.SetSideScroll2D(inputLockDuration);
                }
                else
                {
                    modeController.SetThirdPerson3D(inputLockDuration);
                }
            }
        }
    }
}
