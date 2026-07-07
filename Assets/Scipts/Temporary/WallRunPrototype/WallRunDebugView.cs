using UnityEngine;

namespace Just4Fun.Temporary.WallRun
{
    public sealed class WallRunDebugView : MonoBehaviour
    {
        [SerializeField] private WallRunDetector detector;
        [SerializeField] private WallRunMotor motor;
        [SerializeField, Min(0.01f)] private float normalLength = 0.75f;
        [SerializeField] private Color availableContactColor = Color.yellow;
        [SerializeField] private Color activeContactColor = Color.cyan;

        private void Reset()
        {
            detector = GetComponent<WallRunDetector>();
            motor = GetComponent<WallRunMotor>();
        }

        private void OnDrawGizmosSelected()
        {
            if (detector == null || !detector.HasLastContact)
            {
                return;
            }

            WallRunContact contact = detector.LastContact;
            Gizmos.color = motor != null && motor.IsAttached
                ? activeContactColor
                : availableContactColor;
            Gizmos.DrawSphere(contact.Point, 0.08f);
            Gizmos.DrawLine(
                contact.Point,
                contact.Point + contact.Normal * normalLength);
        }
    }
}
