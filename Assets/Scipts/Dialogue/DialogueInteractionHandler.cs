using Just4Fun.Interaction;

namespace Just4Fun.Dialogue
{
    public sealed class DialogueInteractionHandler : IInteractionHandler
    {
        public InteractionType Type => InteractionType.Dialogue;

        public bool CanHandle(InteractionContext context)
        {
            return DialogueSystem.Instance != null &&
                   context.Interactor != null &&
                   !string.IsNullOrWhiteSpace(context.Id);
        }

        public bool Handle(InteractionContext context)
        {
            return DialogueSystem.Instance != null &&
                   DialogueSystem.Instance.StartDialogue(context.Id, context.Interactor);
        }
    }
}
