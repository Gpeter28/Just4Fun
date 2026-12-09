
using System.Collections;
using StarterAssets;
using UnityEngine;

namespace Just4Fun.PlayerMode
{
    [DisallowMultipleComponent]
    public class PlayerMovementModeController : MonoBehaviour
    {
        [Header("Mode")]
        [SerializeField] private PlayerMovementMode startingMode = PlayerMovementMode.ThirdPerson3D;
        [SerializeField] private Vector3 sideScrollRightDirection = Vector3.right;

        [Header("References")]
        [SerializeField] private ThirdPersonController thirdPersonController;
        [SerializeField] private Unity.Cinemachine.CinemachineVirtualCamera thirdPersonCamera;
        [SerializeField] private Unity.Cinemachine.CinemachineVirtualCamera sideScrollCamera;

        [Header("Camera Priority")]
        [SerializeField] private int activeCameraPriority = 20;
        [SerializeField] private int inactiveCameraPriority = 0;

        public PlayerMovementMode CurrentMode { get; private set; }
        public bool IsSideScroll2D => CurrentMode == PlayerMovementMode.SideScroll2D;
        private bool hasAppliedMode;
        private Coroutine inputLockCoroutine;

        private void Awake()
        {
            if (thirdPersonController == null)
            {
                thirdPersonController = GetComponent<ThirdPersonController>();
            }

            SetMode(startingMode);
        }

        public void SetMode(PlayerMovementMode mode)
        {
            SetMode(mode, 0f);
        }

        public void SetMode(PlayerMovementMode mode, float inputLockDuration)
        {
            if (hasAppliedMode && CurrentMode == mode)
            {
                return;
            }

            CurrentMode = mode;
            hasAppliedMode = true;

            if (thirdPersonController != null)
            {
                thirdPersonController.SetMovementMode(mode, sideScrollRightDirection);
            }

            ApplyCameraPriorities(mode);
            ApplyInputLock(inputLockDuration);
        }

        public void SetSideScroll2D()
        {
            SetMode(PlayerMovementMode.SideScroll2D);
        }

        public void SetSideScroll2D(float inputLockDuration)
        {
            SetMode(PlayerMovementMode.SideScroll2D, inputLockDuration);
        }

        public void SetThirdPerson3D()
        {
            SetMode(PlayerMovementMode.ThirdPerson3D);
        }

        public void SetThirdPerson3D(float inputLockDuration)
        {
            SetMode(PlayerMovementMode.ThirdPerson3D, inputLockDuration);
        }

        private void ApplyCameraPriorities(PlayerMovementMode mode)
        {
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.Priority = mode == PlayerMovementMode.ThirdPerson3D
                    ? activeCameraPriority
                    : inactiveCameraPriority;
            }

            if (sideScrollCamera != null)
            {
                sideScrollCamera.Priority = mode == PlayerMovementMode.SideScroll2D
                    ? activeCameraPriority
                    : inactiveCameraPriority;
            }
        }

        private void ApplyInputLock(float duration)
        {
            if (thirdPersonController == null || duration <= 0f)
            {
                return;
            }

            if (inputLockCoroutine != null)
            {
                StopCoroutine(inputLockCoroutine);
            }

            inputLockCoroutine = StartCoroutine(InputLockRoutine(duration));
        }

        private IEnumerator InputLockRoutine(float duration)
        {
            thirdPersonController.SetGameplayInputEnabled(false);
            yield return new WaitForSeconds(duration);
            thirdPersonController.SetGameplayInputEnabled(true);
            inputLockCoroutine = null;
        }
    }
}
