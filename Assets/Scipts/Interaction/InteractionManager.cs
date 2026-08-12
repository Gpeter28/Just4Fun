using System.Collections.Generic;
using Just4Fun.Dialogue;
using UnityEngine;

namespace Just4Fun.Interaction
{
    public class InteractionManager : MonoBehaviour
    {
        private static InteractionManager instance;

        private readonly Dictionary<InteractionType, IInteractionHandler> handlers = new Dictionary<InteractionType, IInteractionHandler>();

        private static InteractionManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindAnyObjectByType<InteractionManager>();
                }

                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning($"Multiple {nameof(InteractionManager)} instances found. Using {instance.name}.", this);
                return;
            }

            instance = this;
            RegisterDefaultHandlers();
        }

        public static bool TryHandle(InteractionContext context)
        {
            if (context.Type == InteractionType.None)
            {
                Debug.LogWarning("Interactable has no interaction type.", context.Interactable);
                return false;
            }

            InteractionManager manager = Instance;
            if (manager == null)
            {
                Debug.LogWarning($"No {nameof(InteractionManager)} found in the scene.", context.Interactable);
                return false;
            }

            return manager.Handle(context);
        }

        public void Register(IInteractionHandler handler)
        {
            if (handler == null)
            {
                return;
            }

            handlers[handler.Type] = handler;
        }

        private bool Handle(InteractionContext context)
        {
            if (!handlers.TryGetValue(context.Type, out IInteractionHandler handler))
            {
                Debug.LogWarning($"No interaction handler registered for {context.Type}.", context.Interactable);
                return false;
            }

            if (!handler.CanHandle(context))
            {
                return false;
            }

            return handler.Handle(context);
        }

        private void RegisterDefaultHandlers()
        {
            handlers.Clear();
            Register(new ElevatorInteractionHandler());
            Register(new PickupInteractionHandler());
            Register(new DialogueInteractionHandler());
            Register(new GravityChangeInteractionHandler());
        }
    }
}
