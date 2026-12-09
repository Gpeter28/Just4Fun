using System;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Combat
{
    public sealed class HealthComponent : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField, Min(0.01f)] private float maximumHealth = 100f;
        [SerializeField, Min(0f)] private float startingHealth = 100f;

        public event Action<float, float> HealthChanged;
        public event Action HealthDepleted;

        public float CurrentHealth { get; private set; }

        public float MaximumHealth => maximumHealth;

        public bool IsAlive => CurrentHealth > 0f;

        public bool IsDepleted => !IsAlive;

        private void Awake()
        {
            maximumHealth = Mathf.Max(0.01f, maximumHealth);
            startingHealth = Mathf.Clamp(startingHealth, 0f, maximumHealth);
            CurrentHealth = startingHealth;
        }

        private void OnValidate()
        {
            maximumHealth = Mathf.Max(0.01f, maximumHealth);
            startingHealth = Mathf.Clamp(startingHealth, 0f, maximumHealth);
        }

        public DamageResult ApplyDamage(float amount)
        {
            if (amount <= 0f)
            {
                DebugLogger.UnityWarning("Damage amount must be greater than zero.", this);
                return CreateRejectedResult(amount);
            }

            if (IsDepleted)
            {
                DebugLogger.UnityWarning("Cannot apply damage because health is already depleted.", this);
                return CreateRejectedResult(amount);
            }

            float previousHealth = CurrentHealth;
            float appliedAmount = Mathf.Min(amount, previousHealth);
            CurrentHealth = Mathf.Max(0f, previousHealth - appliedAmount);
            bool causedDepletion = IsDepleted;

            DamageResult result = new DamageResult(
                true,
                amount,
                appliedAmount,
                previousHealth,
                CurrentHealth,
                causedDepletion);

            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
            if (causedDepletion)
            {
                HealthDepleted?.Invoke();
            }

            return result;
        }

        private DamageResult CreateRejectedResult(float requestedAmount)
        {
            return new DamageResult(
                false,
                requestedAmount,
                0f,
                CurrentHealth,
                CurrentHealth,
                false);
        }
    }
}
