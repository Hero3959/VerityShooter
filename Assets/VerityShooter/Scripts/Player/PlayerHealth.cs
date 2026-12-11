using System;
using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Utils;

namespace VerityShooter.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public static PlayerHealth Instance { get; private set; }

        public const float MaxHealth = 100f;

        public float Health { get; private set; } = MaxHealth;
        public bool IsAlive => Health > 0f;
        public Transform Transform => transform;

        private float _invulnerable;
        private float _lastDamageTime;

        public event Action<float, float> HealthChanged;
        public event Action Died;
        public event Action<float> Damaged;

        private void Awake()
        {
            Instance = this;
            Health = MaxHealth;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetHealth()
        {
            Health = MaxHealth;
            _invulnerable = 0f;
            HealthChanged?.Invoke(Health, MaxHealth);
        }

        private void Update()
        {
            if (_invulnerable > 0f) _invulnerable -= Time.deltaTime;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || _invulnerable > 0f || info.amount <= 0f) return;
            _invulnerable = 0.16f;
            _lastDamageTime = Time.time;
            Health = Mathf.Max(0f, Health - info.amount);
            HealthChanged?.Invoke(Health, MaxHealth);
            Damaged?.Invoke(info.amount);
            AudioManager.Instance?.PlaySfx("hurt", 0.75f, UnityEngine.Random.Range(0.9f, 1.1f));

            CameraShake shake = Camera.main != null ? Camera.main.GetComponent<CameraShake>() : null;
            if (shake != null) shake.Shake(info.explosion ? 0.8f : 0.35f, info.explosion ? 0.4f : 0.2f);

            if (Health <= 0f)
            {
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            float before = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            if (Health > before) HealthChanged?.Invoke(Health, MaxHealth);
        }

        public void Kill()
        {
            if (!IsAlive) return;
            Health = 0f;
            HealthChanged?.Invoke(Health, MaxHealth);
            Died?.Invoke();
        }

        public float TimeSinceDamage => Time.time - _lastDamageTime;
    }
}
