using UnityEngine;

namespace VerityShooter.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public Vector3 point;
        public Vector3 direction;
        public GameObject source;
        public bool fromPlayer;
        public bool explosion;

        public DamageInfo(float amount, Vector3 point, Vector3 direction, GameObject source, bool fromPlayer, bool explosion = false)
        {
            this.amount = amount;
            this.point = point;
            this.direction = direction;
            this.source = source;
            this.fromPlayer = fromPlayer;
            this.explosion = explosion;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform Transform { get; }
        void TakeDamage(DamageInfo info);
    }
}
