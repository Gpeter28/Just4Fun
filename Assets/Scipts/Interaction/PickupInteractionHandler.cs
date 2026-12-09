using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Interaction
{
    public class PickupInteractionHandler : IInteractionHandler
    {
        private readonly bool destroyPickedObject;

        public PickupInteractionHandler(bool destroyPickedObject = true)
        {
            this.destroyPickedObject = destroyPickedObject;
        }

        public InteractionType Type => InteractionType.Pickup;

        public bool CanHandle(InteractionContext context)
        {
            return context.Target != null;
        }

        public bool Handle(InteractionContext context)
        {
            if (context.Target == null)
            {
                DebugLogger.UnityWarning($"Interaction '{context.Id}' could not find a pickup target.", context.Interactable);
                return false;
            }

            DebugLogger.UnityLog($"Picked up '{context.Id}'.", context.Target);

            if (destroyPickedObject)
            {
                Object.Destroy(context.Target);
            }

            return true;
        }
    }
}
