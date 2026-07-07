using UnityEngine;

namespace Just4Fun.Temporary.WallRun
{
    public enum WallRunState
    {
        Inactive = 0,
        Running = 1,
        Sliding = 2,
        Cooldown = 3
    }

    public readonly struct WallRunMotion
    {
        public WallRunMotion(Vector3 velocity, bool overridesNormalMovement, bool wallJumped)
        {
            Velocity = velocity;
            OverridesNormalMovement = overridesNormalMovement;
            WallJumped = wallJumped;
        }

        public Vector3 Velocity { get; }
        public bool OverridesNormalMovement { get; }
        public bool WallJumped { get; }
    }

    [RequireComponent(typeof(WallRunDetector))]
    public sealed class WallRunMotor : MonoBehaviour
    {
        [SerializeField] private WallRunDetector detector;

        public WallRunState State { get; private set; }
        public bool IsAttached => State == WallRunState.Running || State == WallRunState.Sliding;
        public WallRunContact CurrentContact { get; private set; }

        private float attachedDuration;
        private float cooldownRemaining;
        private float tangentSpeed;
        private float slideSpeed;
        private float verticalSpeed;
        private Vector3 runDirection;

        private void Reset()
        {
            detector = GetComponent<WallRunDetector>();
        }

        private void Awake()
        {
            if (detector == null)
            {
                detector = GetComponent<WallRunDetector>();
            }
        }

        public WallRunMotion Tick(
            bool isGrounded,
            Vector3 currentVelocity,
            Vector3 desiredMoveDirection,
            bool hasMoveInput,
            bool jumpPressed,
            float deltaTime)
        {
            WallRunSettings settings = detector != null ? detector.Settings : null;
            if (settings == null)
            {
                Stop(false);
                return new WallRunMotion(currentVelocity, false, false);
            }

            deltaTime = Mathf.Max(0f, deltaTime);

            if (isGrounded)
            {
                Stop(false);
                return new WallRunMotion(currentVelocity, false, false);
            }

            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - deltaTime);
                State = cooldownRemaining > 0f
                    ? WallRunState.Cooldown
                    : WallRunState.Inactive;
                return new WallRunMotion(currentVelocity, false, false);
            }

            Vector3 preferredDirection = desiredMoveDirection.sqrMagnitude > 0.0001f
                ? desiredMoveDirection
                : currentVelocity;

            if (!IsAttached)
            {
                if (!TryEnter(currentVelocity, preferredDirection, settings))
                {
                    return new WallRunMotion(currentVelocity, false, false);
                }
            }
            else if (!RefreshContact(preferredDirection, settings))
            {
                Stop(true);
                return new WallRunMotion(currentVelocity, false, false);
            }

            attachedDuration += deltaTime;
            if (attachedDuration >= settings.MaximumRunDuration)
            {
                Stop(true);
                return new WallRunMotion(currentVelocity, false, false);
            }

            Vector3 playerUp = transform.up;
            runDirection = CurrentContact.Surface.ResolveRunDirection(
                playerUp,
                CurrentContact.Normal,
                preferredDirection);

            if (runDirection.sqrMagnitude <= 0.0001f)
            {
                Stop(true);
                return new WallRunMotion(currentVelocity, false, false);
            }

            if (jumpPressed && CurrentContact.Surface.AllowWallJump)
            {
                Vector3 jumpVelocity =
                    CurrentContact.Normal * settings.WallJumpAwaySpeed +
                    playerUp * settings.WallJumpUpSpeed +
                    runDirection * tangentSpeed * settings.WallJumpTangentRetention;

                Stop(true);
                return new WallRunMotion(jumpVelocity, false, true);
            }

            Vector3 wallVelocity;
            if (hasMoveInput)
            {
                State = WallRunState.Running;
                tangentSpeed = Mathf.MoveTowards(
                    tangentSpeed,
                    settings.RunSpeed,
                    settings.RunAcceleration * deltaTime);
                verticalSpeed = Mathf.MoveTowards(
                    verticalSpeed,
                    settings.WallRunVerticalSpeed,
                    settings.VerticalSpeedChangeRate * deltaTime);
                slideSpeed = Mathf.Max(0f, -verticalSpeed);

                wallVelocity =
                    runDirection * tangentSpeed +
                    playerUp * verticalSpeed -
                    CurrentContact.Normal * settings.WallStickSpeed;
            }
            else
            {
                State = WallRunState.Sliding;
                tangentSpeed = Mathf.MoveTowards(
                    tangentSpeed,
                    0f,
                    settings.TangentialDeceleration * deltaTime);
                slideSpeed = Mathf.MoveTowards(
                    slideSpeed,
                    settings.MaximumSlideSpeed,
                    settings.SlideAcceleration * deltaTime);
                verticalSpeed = -slideSpeed;

                wallVelocity =
                    runDirection * tangentSpeed -
                    playerUp * slideSpeed -
                    CurrentContact.Normal * settings.WallStickSpeed;
            }

            return new WallRunMotion(wallVelocity, true, false);
        }

        private bool TryEnter(
            Vector3 currentVelocity,
            Vector3 preferredDirection,
            WallRunSettings settings)
        {
            if (!detector.TryFindWall(preferredDirection, out WallRunContact contact))
            {
                return false;
            }

            Vector3 playerUp = transform.up;
            Vector3 planarVelocity = Vector3.ProjectOnPlane(currentVelocity, playerUp);
            float requiredSpeed = contact.Surface.MinimumEntrySpeedOverride >= 0f
                ? contact.Surface.MinimumEntrySpeedOverride
                : settings.MinimumEntrySpeed;

            if (planarVelocity.magnitude < requiredSpeed ||
                Vector3.Dot(currentVelocity, contact.Normal) > settings.MaximumAwaySpeed)
            {
                return false;
            }

            CurrentContact = contact;
            runDirection = contact.Surface.ResolveRunDirection(
                playerUp,
                contact.Normal,
                preferredDirection);

            if (runDirection.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            attachedDuration = 0f;
            tangentSpeed = Mathf.Max(0f, Vector3.Dot(currentVelocity, runDirection));
            verticalSpeed = Vector3.Dot(currentVelocity, playerUp);
            slideSpeed = Mathf.Max(0f, -verticalSpeed);
            State = WallRunState.Running;
            return true;
        }

        private bool RefreshContact(Vector3 preferredDirection, WallRunSettings settings)
        {
            if (!detector.TryFindWall(preferredDirection, out WallRunContact nextContact))
            {
                return false;
            }

            if (Vector3.Angle(CurrentContact.Normal, nextContact.Normal) >
                settings.MaximumNormalChangeAngle)
            {
                return false;
            }

            CurrentContact = nextContact;
            return true;
        }

        private void Stop(bool startCooldown)
        {
            WallRunSettings settings = detector != null ? detector.Settings : null;

            attachedDuration = 0f;
            tangentSpeed = 0f;
            slideSpeed = 0f;
            verticalSpeed = 0f;
            runDirection = Vector3.zero;
            CurrentContact = default;

            if (startCooldown && settings != null && settings.ReacquireCooldown > 0f)
            {
                cooldownRemaining = settings.ReacquireCooldown;
                State = WallRunState.Cooldown;
            }
            else
            {
                cooldownRemaining = 0f;
                State = WallRunState.Inactive;
            }
        }
    }
}
