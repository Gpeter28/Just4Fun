
namespace Just4Fun.Combat
{
    public readonly struct DamageResult
    {
        public DamageResult(
            bool applied,
            float requestedAmount,
            float appliedAmount,
            float previousHealth,
            float currentHealth,
            bool causedDeath)
        {
            Applied = applied;
            RequestedAmount = requestedAmount;
            AppliedAmount = appliedAmount;
            PreviousHealth = previousHealth;
            CurrentHealth = currentHealth;
            CausedDeath = causedDeath;
        }

        public bool Applied { get; }

        public float RequestedAmount { get; }

        public float AppliedAmount { get; }

        public float PreviousHealth { get; }

        public float CurrentHealth { get; }

        public bool CausedDeath { get; }
    }
}

