using UnityEngine;

namespace Just4Fun.Interaction
{
    public readonly struct InteractionContext
    {
        public InteractionContext(Interactable interactable, GameObject interactor)
        {
            Interactable = interactable;
            Interactor = interactor;
        }

        public Interactable Interactable { get; }

        public GameObject Interactor { get; }

        public InteractionType Type => Interactable != null ? Interactable.InteractionType : InteractionType.None;

        public string Id => Interactable != null ? Interactable.InteractionId : string.Empty;

        public GameObject Target => Interactable != null ? Interactable.Target : null;
    }
}
