using UnityEngine;

namespace Just4Fun.Interaction
{
    public interface IInteractable
    {
        Transform InteractionTransform { get; }

        string PromptText { get; }

        float InteractionRange { get; }

        bool RequiresLineOfSight { get; }

        bool CanInteract(GameObject interactor);

        void Interact(GameObject interactor);
    }
}
