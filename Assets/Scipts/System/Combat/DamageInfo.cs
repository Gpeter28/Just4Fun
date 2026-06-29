using UnityEngine;


namespace Just4Fun.Combat
{
    public readonly struct DamageInfo
    {
        public DamageInfo(
            float amount,
            GameObject source,
            GameObject instigator,
            Vector3 hitPoint,
            Vector3 direction,
            DamageType damageType)
        {
            Amount = amount;
            Source = source;
            Instigator = instigator;
            HitPoint = hitPoint;
            Direction = direction;
            DamageType = damageType;
        }

        public float Amount { get; }

        public GameObject Source { get; }

        public GameObject Instigator { get; }

        public Vector3 HitPoint { get; }

        public Vector3 Direction { get; }

        public DamageType DamageType { get; }
    }
}
