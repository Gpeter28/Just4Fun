using Just4Fun.Gravity;

namespace Just4Fun.Interaction
{
    public sealed class GravityChangeInteractionHandler : IInteractionHandler
    {
        public InteractionType Type => InteractionType.GravityChange;

        public bool CanHandle(InteractionContext context)
        {
            return context.Interactor != null &&
                   context.Target != null &&
                   context.Target.GetComponentInParent<GravityChangePoint>() != null;
        }

        public bool Handle(InteractionContext context)
        {
            GravityChangePoint point = context.Target.GetComponentInParent<GravityChangePoint>();
            return point != null && point.Begin(context.Interactor);
        }
    }
}
