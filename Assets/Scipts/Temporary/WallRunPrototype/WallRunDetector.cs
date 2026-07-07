using UnityEngine;

namespace Just4Fun.Temporary.WallRun
{
    public enum WallRunSide
    {
        Left = -1,
        Right = 1
    }

    public readonly struct WallRunContact
    {
        public WallRunContact(
            Collider collider,
            WallRunnableSurface surface,
            Vector3 point,
            Vector3 normal,
            float distance,
            WallRunSide side)
        {
            Collider = collider;
            Surface = surface;
            Point = point;
            Normal = normal;
            Distance = distance;
            Side = side;
        }

        public Collider Collider { get; }
        public WallRunnableSurface Surface { get; }
        public Vector3 Point { get; }
        public Vector3 Normal { get; }
        public float Distance { get; }
        public WallRunSide Side { get; }
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class WallRunDetector : MonoBehaviour
    {
        [SerializeField] private WallRunSettings settings;
        [SerializeField] private CharacterController characterController;

        public WallRunSettings Settings => settings;
        public bool HasLastContact { get; private set; }
        public WallRunContact LastContact { get; private set; }

        private void Reset()
        {
            characterController = GetComponent<CharacterController>();
        }

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }
        }

        public bool TryFindWall(Vector3 preferredDirection, out WallRunContact contact)
        {
            contact = default;
            HasLastContact = false;

            if (settings == null || characterController == null)
            {
                return false;
            }

            Vector3 playerUp = transform.up;
            Vector3 planarForward = Vector3.ProjectOnPlane(preferredDirection, playerUp);
            if (planarForward.sqrMagnitude <= 0.0001f)
            {
                planarForward = Vector3.ProjectOnPlane(transform.forward, playerUp);
            }

            if (planarForward.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            planarForward.Normalize();
            Vector3 playerRight = Vector3.Cross(playerUp, planarForward).normalized;

            bool foundLeft = TryProbeSide(-playerRight, WallRunSide.Left, out WallRunContact leftContact);
            bool foundRight = TryProbeSide(playerRight, WallRunSide.Right, out WallRunContact rightContact);

            if (!foundLeft && !foundRight)
            {
                return false;
            }

            if (foundLeft && foundRight)
            {
                Vector3 leftDirection = leftContact.Surface.ResolveRunDirection(
                    playerUp,
                    leftContact.Normal,
                    planarForward);
                Vector3 rightDirection = rightContact.Surface.ResolveRunDirection(
                    playerUp,
                    rightContact.Normal,
                    planarForward);

                float leftScore = Vector3.Dot(leftDirection, planarForward) - leftContact.Distance;
                float rightScore = Vector3.Dot(rightDirection, planarForward) - rightContact.Distance;
                contact = leftScore >= rightScore ? leftContact : rightContact;
            }
            else
            {
                contact = foundLeft ? leftContact : rightContact;
            }

            LastContact = contact;
            HasLastContact = true;
            return true;
        }

        private bool TryProbeSide(
            Vector3 castDirection,
            WallRunSide side,
            out WallRunContact contact)
        {
            contact = default;

            Vector3 center = transform.TransformPoint(characterController.center);
            Vector3 verticalOffset = transform.up * settings.ProbeVerticalOffset;
            Vector3 upperOrigin = center + verticalOffset;
            Vector3 lowerOrigin = center - verticalOffset;

            bool upperHitFound = Physics.SphereCast(
                upperOrigin,
                settings.ProbeRadius,
                castDirection,
                out RaycastHit upperHit,
                settings.DetectionDistance,
                settings.WallLayers,
                QueryTriggerInteraction.Ignore);

            bool lowerHitFound = Physics.SphereCast(
                lowerOrigin,
                settings.ProbeRadius,
                castDirection,
                out RaycastHit lowerHit,
                settings.DetectionDistance,
                settings.WallLayers,
                QueryTriggerInteraction.Ignore);

            if (!upperHitFound || !lowerHitFound)
            {
                return false;
            }

            WallRunnableSurface upperSurface =
                upperHit.collider.GetComponentInParent<WallRunnableSurface>();
            WallRunnableSurface lowerSurface =
                lowerHit.collider.GetComponentInParent<WallRunnableSurface>();

            if (upperSurface == null ||
                upperSurface != lowerSurface ||
                !upperSurface.WallRunEnabled)
            {
                return false;
            }

            Vector3 normal = (upperHit.normal + lowerHit.normal).normalized;
            if (normal.sqrMagnitude <= 0.0001f ||
                Mathf.Abs(Vector3.Dot(normal, transform.up)) > settings.MaximumWallUpDot)
            {
                return false;
            }

            contact = new WallRunContact(
                upperHit.collider,
                upperSurface,
                (upperHit.point + lowerHit.point) * 0.5f,
                normal,
                Mathf.Min(upperHit.distance, lowerHit.distance),
                side);
            return true;
        }
    }
}
