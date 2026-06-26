namespace Just4Fun.Interaction
{
    public interface IInteractionHandler
    {
        InteractionType Type { get; }

        bool CanHandle(InteractionContext context);

        bool Handle(InteractionContext context);
    }
}
