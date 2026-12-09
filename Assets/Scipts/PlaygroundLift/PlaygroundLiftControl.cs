using UnityEngine;

namespace Just4Fun.PlaygroundLift
{
    public sealed class PlaygroundLiftControl : MonoBehaviour
    {
        public enum ControlKind { RelayA, RelayB, Lift }
        public PlaygroundLiftFlow Flow;
        public ControlKind Kind;

        public bool TryUse(GameObject player)
        {
            return Kind switch
            {
                ControlKind.RelayA => Flow.ActivateRelay(true),
                ControlKind.RelayB => Flow.ActivateRelay(false),
                _ => Flow.RequestTravel(player)
            };
        }
    }
}
