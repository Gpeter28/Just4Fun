using UnityEngine;

namespace Just4Fun.Interaction
{
    public class Interactable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private InteractionType interactionType = InteractionType.None;
        [SerializeField] private string interactionId;
        [SerializeField] private GameObject target;
        [SerializeField] private string promptText = "Press F to interact";
        [SerializeField] private int order;
        [SerializeField] private float interactionRange = 2f;
        [SerializeField] private bool requireLineOfSight;
        [SerializeField] private bool canInteractOnce;

        private bool hasInteracted;

        public Transform InteractionTransform => transform;

        public InteractionType InteractionType => interactionType;

        public string InteractionId => interactionId;

        public GameObject Target => target != null ? target : gameObject;

        public string PromptText => promptText;

        public int Order => order;

        public float InteractionRange => Mathf.Max(0f, interactionRange);

        public bool RequiresLineOfSight => requireLineOfSight;

        public bool CanInteract(GameObject interactor)
        {
            return isActiveAndEnabled && (!canInteractOnce || !hasInteracted);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            InteractionContext context = new InteractionContext(this, interactor);
            if (InteractionManager.TryHandle(context))
            {
                hasInteracted = true;
            }
        }

        public void ResetInteraction()
        {
            hasInteracted = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, InteractionRange);
        }
    }
}
