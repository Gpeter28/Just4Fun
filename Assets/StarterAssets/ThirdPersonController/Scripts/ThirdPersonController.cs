using UnityEngine;
using Just4Fun.Gravity;
using Just4Fun.PlayerMode;
#if ENABLE_INPUT_SYSTEM 
using UnityEngine.InputSystem;
#endif

/* Note: animations are called via the controller for both the character and capsule using animator null checks
 */

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM 
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 2.0f;

        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 5.335f;

        [Tooltip("How fast the character turns to face movement direction")]
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;

        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        public AudioSource AudioFootsteps;
        public AudioSource LandingAudio;
        public AudioSource AudioFoley;
        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;

        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.50f;

        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;

        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;

        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.28f;

        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;

        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 70.0f;

        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -30.0f;

        [Tooltip("Additional degress to override the camera. Useful for fine tuning camera position when locked")]
        public float CameraAngleOverride = 0.0f;

        [Tooltip("For locking the camera position on all axis")]
        public bool LockCameraPosition = false;

        // cinemachine
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _animationBlend;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;
        private Vector3 _lastMoveDirection;
        private Vector3 _cameraPlanarForward;
        private Vector3 _sideScrollRightDirection = Vector3.right;
        private PlayerMovementMode _movementMode = PlayerMovementMode.ThirdPerson3D;
        private bool _gameplayInputEnabled = true;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        // animation IDs
        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;

#if ENABLE_INPUT_SYSTEM 
        private PlayerInput _playerInput;
#endif
        private Animator _animator;
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;
        private global::Just4Fun.FootStep.FootstepSystem _footstepSystem;

        // ## 修改开始 ##
        private bool _isOnMovingPlatform;
        private const float _movingPlatformProbeDistance = 0.4f;
        // ##修改结束##

        private const float _threshold = 0.01f;

        private bool _hasAnimator;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
            }
        }


        private void Awake()
        {
            // get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _cameraPlanarForward = Vector3.ProjectOnPlane(CinemachineCameraTarget.transform.forward, GravitySystem.Up).normalized;
            if (_cameraPlanarForward.sqrMagnitude <= _threshold)
            {
                _cameraPlanarForward = Vector3.ProjectOnPlane(transform.forward, GravitySystem.Up).normalized;
            }
            _lastMoveDirection = Vector3.ProjectOnPlane(transform.forward, GravitySystem.Up).normalized;

            _hasAnimator = TryGetComponent(out _animator);
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
            _footstepSystem = GetComponent<global::Just4Fun.FootStep.FootstepSystem>();
#if ENABLE_INPUT_SYSTEM 
            _playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            AssignAnimationIDs();

            // reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        private void Update()
        {
            _hasAnimator = TryGetComponent(out _animator);

            if (!_gameplayInputEnabled)
            {
                return;
            }

            // ## 修改开始 ##
            GroundedCheck();
            JumpAndGravity();
            // ##修改结束##
            Move();
        }

        private void LateUpdate()
        {
            if (!_gameplayInputEnabled)
            {
                return;
            }

            if (_movementMode == PlayerMovementMode.SideScroll2D)
            {
                return;
            }

            CameraRotation();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
        }

        private void GroundedCheck()
        {
            // ## 修改开始 ##
            _isOnMovingPlatform = TryGetMovingPlatformBelow(out _);
            // ##修改结束##

            // set sphere position, with offset
            Vector3 spherePosition = transform.position - GravitySystem.Up * GroundedOffset;
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers,
                QueryTriggerInteraction.Ignore);

            // ## 修改开始 ##
            if (!Grounded && _isOnMovingPlatform)
            {
                Grounded = true;
            }
            // ##修改结束##

            // update animator if using character
            if (_hasAnimator)
            {
                _animator.SetBool(_animIDGrounded, Grounded);
            }
        }

        private void CameraRotation()
        {
            Vector3 gravityUp = GravitySystem.Up;
            Vector3 projectedForward = Vector3.ProjectOnPlane(_cameraPlanarForward, gravityUp);
            if (projectedForward.sqrMagnitude <= _threshold)
            {
                projectedForward = Vector3.ProjectOnPlane(CinemachineCameraTarget.transform.forward, gravityUp);
            }

            if (projectedForward.sqrMagnitude <= _threshold)
            {
                projectedForward = Vector3.ProjectOnPlane(transform.forward, gravityUp);
            }

            _cameraPlanarForward = projectedForward.normalized;

            // if there is an input and camera position is not fixed
            if (_input.look.sqrMagnitude >= _threshold && !LockCameraPosition)
            {
                //Don't multiply mouse input by Time.deltaTime;
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

                float yawDelta = _input.look.x * deltaTimeMultiplier;
                _cameraPlanarForward = Quaternion.AngleAxis(yawDelta, gravityUp) * _cameraPlanarForward;
                _cinemachineTargetPitch += _input.look.y * deltaTimeMultiplier;
            }

            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

            Vector3 cameraRight = Vector3.Cross(gravityUp, _cameraPlanarForward).normalized;
            Vector3 viewDirection = Quaternion.AngleAxis(
                _cinemachineTargetPitch + CameraAngleOverride,
                cameraRight) * _cameraPlanarForward;

            CinemachineCameraTarget.transform.rotation = Quaternion.LookRotation(viewDirection, gravityUp);
        }

        private void Move()
        {
            Vector2 moveInput = _input.move;
            if (_movementMode == PlayerMovementMode.SideScroll2D)
            {
                moveInput.y = 0f;
            }

            // set target speed based on move speed, sprint speed and if sprint is pressed
            float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;

            // a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

            // note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is no input, set the target speed to 0
            if (moveInput == Vector2.zero) targetSpeed = 0.0f;

            // a reference to the players current horizontal velocity
            // ## 修改开始 ##
            float currentHorizontalSpeed = _speed;
            // ##修改结束##

            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? moveInput.magnitude : 1f;

            // accelerate or decelerate to target speed
            if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                // creates curved result rather than a linear one giving a more organic speed change
                // note T in Lerp is clamped, so we don't need to clamp our speed
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude,
                    Time.deltaTime * SpeedChangeRate);

                // round speed to 3 decimal places
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            // Build movement on the plane perpendicular to the current gravity.
            Vector3 gravityUp = GravitySystem.Up;
            Vector3 cameraForward = Vector3.ProjectOnPlane(_mainCamera.transform.forward, gravityUp).normalized;
            if (cameraForward.sqrMagnitude <= _threshold)
            {
                cameraForward = Vector3.ProjectOnPlane(CinemachineCameraTarget.transform.forward, gravityUp).normalized;
            }

            Vector3 cameraRight = Vector3.Cross(gravityUp, cameraForward).normalized;
            Vector3 inputDirection;
            if (_movementMode == PlayerMovementMode.SideScroll2D)
            {
                Vector3 sideScrollRight = Vector3.ProjectOnPlane(_sideScrollRightDirection, gravityUp).normalized;
                if (sideScrollRight.sqrMagnitude <= _threshold)
                {
                    sideScrollRight = Vector3.ProjectOnPlane(Vector3.right, gravityUp).normalized;
                }

                inputDirection = sideScrollRight * Mathf.Sign(moveInput.x);
            }
            else
            {
                inputDirection = (cameraRight * moveInput.x + cameraForward * moveInput.y).normalized;
            }

            // note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is a move input rotate player when the player is moving
            if (moveInput != Vector2.zero)
            {
                _lastMoveDirection = inputDirection;
                Quaternion targetRotation = Quaternion.LookRotation(_lastMoveDirection, gravityUp);
                float rotationLerp = RotationSmoothTime <= 0f
                    ? 1f
                    : 1f - Mathf.Exp(-Time.deltaTime / RotationSmoothTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationLerp);
            }

            Vector3 targetDirection = Vector3.ProjectOnPlane(_lastMoveDirection, gravityUp).normalized;
            if (targetDirection.sqrMagnitude <= _threshold)
            {
                targetDirection = Vector3.ProjectOnPlane(transform.forward, gravityUp).normalized;
            }

            // move the player
            // ## 修改开始 ##
            Vector3 movingPlatformDelta = GetMovingPlatformDelta();
            Vector3 characterMove = targetDirection.normalized * (_speed * Time.deltaTime) +
                                    gravityUp * (_verticalVelocity * Time.deltaTime);

            _controller.Move(movingPlatformDelta + characterMove);
            // ##修改结束##

            // update animator if using character
            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend);
                _animator.SetFloat(_animIDMotionSpeed, inputMagnitude);
            }
        }

        // ## 修改开始 ##
        private Vector3 GetMovingPlatformDelta()
        {
            if (!Grounded)
            {
                return Vector3.zero;
            }

            if (!TryGetMovingPlatformBelow(out Component elevator))
            {
                return Vector3.zero;
            }

            if (elevator is global::ElevatorSystem original)
                return original.DeltaPosition;
            return ((Just4Fun.PlaygroundLift.TimelineLiftDevice)elevator).DeltaPosition;
        }

        private bool TryGetMovingPlatformBelow(out Component elevator)
        {
            Vector3 castOrigin = transform.position - GravitySystem.Up * GroundedOffset;
            float castRadius = Mathf.Max(0.05f, GroundedRadius * 0.95f);
            float castDistance = Mathf.Abs(GroundedOffset) + _movingPlatformProbeDistance;

            if (Physics.SphereCast(castOrigin, castRadius, GravitySystem.Down, out RaycastHit hit, castDistance, GroundLayers, QueryTriggerInteraction.Ignore))
            {
                elevator = hit.collider.GetComponentInParent<global::ElevatorSystem>();
                if (elevator == null)
                    elevator = hit.collider.GetComponentInParent<Just4Fun.PlaygroundLift.TimelineLiftDevice>();
                return elevator != null;
            }

            elevator = null;
            return false;
        }
        // ##修改结束##

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                // reset the fall timeout timer
                _fallTimeoutDelta = FallTimeout;

                // update animator if using character
                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDJump, false);
                    _animator.SetBool(_animIDFreeFall, false);
                }

                // stop our velocity dropping infinitely when grounded
                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                // Jump
                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    // the square root of H * -2 * G = how much velocity needed to reach desired height
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * CurrentGravityAcceleration);

                    // update animator if using character
                    if (_hasAnimator)
                    {
                        _animator.SetBool(_animIDJump, true);
                    }
                }

                // jump timeout
                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                // reset the jump timeout timer
                _jumpTimeoutDelta = JumpTimeout;

                // fall timeout
                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }
                else
                {
                    // update animator if using character
                    if (_hasAnimator)
                    {
                        _animator.SetBool(_animIDFreeFall, true);
                    }
                }

                // if we are not grounded, do not jump
                _input.jump = false;
            }

            // apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
            if (_verticalVelocity > -_terminalVelocity)
            {
                _verticalVelocity += CurrentGravityAcceleration * Time.deltaTime;
            }
        }

        private float CurrentGravityAcceleration
        {
            get
            {
                return GravitySystem.Instance != null
                    ? -GravitySystem.Instance.GravityMagnitude
                    : Gravity;
            }
        }

        public void SetGameplayInputEnabled(bool value)
        {
            _gameplayInputEnabled = value;
            if (_input != null)
            {
                _input.move = Vector2.zero;
                _input.look = Vector2.zero;
                _input.jump = false;
                _input.sprint = false;
            }

            if (value)
            {
                AlignCameraToGravity();
            }
        }

        public void ResetGravityVelocity()
        {
            _verticalVelocity = 0f;
        }

        public void SetMovementMode(PlayerMovementMode mode, Vector3 sideScrollRightDirection)
        {
            _movementMode = mode;

            Vector3 projectedSideScrollRight = Vector3.ProjectOnPlane(sideScrollRightDirection, GravitySystem.Up).normalized;
            if (projectedSideScrollRight.sqrMagnitude > _threshold)
            {
                _sideScrollRightDirection = projectedSideScrollRight;
            }

            if (_input != null)
            {
                _input.look = Vector2.zero;
            }

            if (mode == PlayerMovementMode.ThirdPerson3D)
            {
                AlignCameraToGravity();
            }
        }

        public void AlignCameraToGravity()
        {
            Vector3 gravityUp = GravitySystem.Up;
            _cameraPlanarForward = Vector3.ProjectOnPlane(CinemachineCameraTarget.transform.forward, gravityUp).normalized;
            if (_cameraPlanarForward.sqrMagnitude <= _threshold)
            {
                _cameraPlanarForward = Vector3.ProjectOnPlane(transform.forward, gravityUp).normalized;
            }

            _lastMoveDirection = Vector3.ProjectOnPlane(transform.forward, gravityUp).normalized;
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            // when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
            Gizmos.DrawSphere(
                transform.position - GravitySystem.Up * GroundedOffset,
                GroundedRadius);
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (_footstepSystem != null)
                {
                    _footstepSystem.PlayFootstep();
                    return;
                }

                if (AudioFootsteps != null)
                    AudioFootsteps.Play();
                if (AudioFoley != null)
                    AudioFoley.Play();
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (_footstepSystem != null)
                {
                    _footstepSystem.PlayLanding();
                    return;
                }

                if (LandingAudio != null)
                    LandingAudio.Play();

            }
        }
    }
}
