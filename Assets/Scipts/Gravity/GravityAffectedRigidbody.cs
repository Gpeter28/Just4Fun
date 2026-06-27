using UnityEngine;

namespace Just4Fun.Gravity
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GravityAffectedRigidbody : MonoBehaviour
    {
        private Rigidbody body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            if (GravitySystem.Instance != null)
            {
                GravitySystem.Instance.GravityChanged += OnGravityChanged;
            }
        }

        private void Start()
        {
            if (GravitySystem.Instance != null)
            {
                GravitySystem.Instance.GravityChanged -= OnGravityChanged;
                GravitySystem.Instance.GravityChanged += OnGravityChanged;
            }
        }

        private void OnDisable()
        {
            if (GravitySystem.Instance != null)
            {
                GravitySystem.Instance.GravityChanged -= OnGravityChanged;
            }
        }

        private void OnGravityChanged(Vector3 previousDown, Vector3 currentDown)
        {
            if (body != null && !body.isKinematic)
            {
                body.WakeUp();
            }
        }
    }
}
