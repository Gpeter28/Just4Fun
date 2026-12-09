using System;
using Just4Fun.Utils;
using UnityEngine;

namespace Just4Fun.Combat
{
    [RequireComponent(typeof(HealthComponent))]
    public sealed class DamageReceiver : MonoBehaviour
    {
        [SerializeField] private HealthComponent health;

        public event Action<DamageInfo, DamageResult> DamageReceived;
        public event Action<DamageInfo> Killed;

        public HealthComponent Health => health;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<HealthComponent>();
            }
        }

        public DamageResult ReceiveDamage(DamageInfo damageInfo)
        {
            if (health == null)
            {
                DebugLogger.UnityError($"{nameof(DamageReceiver)} requires a {nameof(HealthComponent)}.", this);
                return new DamageResult(
                    false,
                    damageInfo.Amount,
                    0f,
                    0f,
                    0f,
                    false);
            }

            DamageResult result = health.ApplyDamage(damageInfo.Amount);
            if (!result.Applied)
            {
                return result;
            }

            DamageReceived?.Invoke(damageInfo, result);
            if (result.CausedDeath)
            {
                Killed?.Invoke(damageInfo);
            }

            return result;
        }
    }
}
