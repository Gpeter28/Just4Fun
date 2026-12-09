using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Interaction
{
    public class ElevatorInteractionHandler : IInteractionHandler
    {
        public InteractionType Type => InteractionType.Elevator;

        public bool CanHandle(InteractionContext context)
        {
            return context.Target?.GetComponentInParent<Just4Fun.PlaygroundLift.PlaygroundLiftControl>() != null ||
                   FindElevator(context) != null;
        }

        public bool Handle(InteractionContext context)
        {
            var control = context.Target?.GetComponentInParent<Just4Fun.PlaygroundLift.PlaygroundLiftControl>();
            if (control != null) return control.TryUse(context.Interactor);
            ElevatorSystem elevator = FindElevator(context);
            if (elevator == null)
            {
                DebugLogger.UnityWarning($"Interaction '{context.Id}' could not find an ElevatorSystem target.", context.Interactable);
                return false;
            }

            elevator.MoveElevator();
            return true;
        }

        private static ElevatorSystem FindElevator(InteractionContext context)
        {
            GameObject target = context.Target;
            if (target == null)
            {
                return null;
            }

            return target.GetComponentInParent<ElevatorSystem>();
        }
    }
}
