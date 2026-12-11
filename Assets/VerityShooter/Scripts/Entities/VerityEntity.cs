using System;
using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Player;
using VerityShooter.Utils;

namespace VerityShooter.Entities
{
    public enum EntityState
    {
        Idle,
        Moving,
        Jumping,
        Chasing,
        Attacking,
        TakingDamage,
        Dead
    }

    /// <summary>
    /// A yellow (or coloured) Verity: a grinning sphere that hops at the player.
    /// Behaviour flags come from <see cref="EntityDefinition"/> so the six colour
    /// variants share one component: splitting, slow zones, teleports, summons and buffs.
    /// </summary>
    public class VerityEntity : MonoBehaviour, IDamageable
    {
        public EntityDefinition Definition { get; private set; }
        public EntityState State { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive => State != EntityState.Dead && Health > 0f;
        public Transform Transform => transform;
        public bool IsMini => Definition != null && Definition.mini;

        private EntitySpawner _spawner;
        private Rigidbody _body;
        private SphereCollider _collider;
        private Transform _visual;
        private Renderer _bodyRenderer;
        private Renderer _faceRenderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _home;
        private Vector3 _wanderDirection;
        private float _hopTimer;
        private float _attackTimer;
        private float _teleportTimer;
        private float _summonTimer;
        private float _buffTimer;
        private float _wanderTimer;
        private float _groundTime;
        private float _flashTimer;
        private float _stunTimer;
        private float _spawnAnim;
        private float _deathTimer;
        private float _buffUntil;
        private float _buffMultiplier = 1f;
        private float _lastHitSound;
        private bool _grounded;

        public void Configure(EntityDefinition definition, EntitySpawner spawner, Rigidbody body, SphereCollider collider,
            Transform visual, Renderer bodyRenderer, Renderer faceRenderer)
        {
            Definition = definition;
            _spawner = spawner;
            _body = body;
            _collider = collider;
            _visual = visual;
            _bodyRenderer = bodyRenderer;
            _faceRenderer = faceRenderer;
            _mpb = new MaterialPropertyBlock();
        }

        public void Activate(Vector3 position)
        {
            if (Definition == null) return;
            gameObject.SetActive(true);
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            _home = position;
            _wanderDirection = transform.forward;
            _wanderTimer = 0f;
            Health = Definition.maxHealth;
            State = EntityState.Idle;
            _hopTimer = UnityEngine.Random.Range(0.05f, Definition.jumpInterval);
            _attackTimer = 0.6f;
            _teleportTimer = Definition.teleportInterval;
            _summonTimer = Definition.summonInterval;
            _buffTimer = Definition.buffInterval;
            _groundTime = -10f;
            _flashTimer = 0f;
            _stunTimer = 0f;
            _deathTimer = 0f;
            _spawnAnim = 0f;
            _buffUntil = 0f;
            _buffMultiplier = 1f;
            _grounded = false;

            if (_body != null)
            {
                _body.isKinematic = false;
                _body.useGravity = true;
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.WakeUp();
            }
            if (_collider != null)
            {
                _collider.enabled = true;
                _collider.radius = Definition.radius;
            }
            if (_visual != null)
            {
                _visual.localScale = Vector3.one * 0.05f;
                _visual.localRotation = Quaternion.identity;
            }
            if (_mpb != null)
            {
                _mpb.Clear();
                if (_bodyRenderer != null) _bodyRenderer.SetPropertyBlock(_mpb);
                if (_faceRenderer != null) _faceRenderer.SetPropertyBlock(_mpb);
            }

            CombatRegistry.Register(this);
            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.PulseRing(position, Definition.radius * 3f, Definition.color, 0.4f);
            }
        }

        public void Deactivate()
        {
            CombatRegistry.Unregister(this);
            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.isKinematic = true;
            }
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Definition == null) return;
            float dt = Time.deltaTime;

            if (State == EntityState.Dead)
            {
                UpdateDeath(dt);
                return;
            }

            if (_spawnAnim < 1f)
            {
                _spawnAnim = Mathf.Min(1f, _spawnAnim + dt * 4.2f);
                if (_visual != null)
                {
                    float s = Mathf.SmoothStep(0.08f, 1f, _spawnAnim);
                    _visual.localScale = new Vector3(s, s, s);
                }
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f)
                {
                    if (_bodyRenderer != null) _bodyRenderer.SetPropertyBlock(null);
                    if (_faceRenderer != null) _faceRenderer.SetPropertyBlock(null);
                }
            }

            if (_stunTimer > 0f) _stunTimer -= dt;
            if (_attackTimer > 0f) _attackTimer -= dt;

            PlayerController player = GameRoot.Instance != null ? GameRoot.Instance.Player : null;
            if (player == null || player.Health == null || !player.Health.IsAlive)
            {
                State = EntityState.Idle;
                return;
            }

            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;

            if (distance <= Definition.attackRange && _attackTimer <= 0f && _stunTimer <= 0f)
            {
                _attackTimer = Definition.attackCooldown;
                State = EntityState.Attacking;
                Attack(player, delta, distance);
            }

            if (Definition.canTeleport && _teleportTimer > 0f)
            {
                _teleportTimer -= dt;
                if (_teleportTimer <= 0f)
                {
                    _teleportTimer = Definition.teleportInterval;
                    TeleportNear(player.transform.position);
                }
            }

            if (Definition.canSummon && distance < Definition.aggroRange)
            {
                _summonTimer -= dt;
                if (_summonTimer <= 0f)
                {
                    _summonTimer = Definition.summonInterval;
                    Summon();
                }
            }

            if (Definition.buffsAllies)
            {
                _buffTimer -= dt;
                if (_buffTimer <= 0f)
                {
                    _buffTimer = Definition.buffInterval;
                    BuffNearbyAllies();
                }
            }

            if (distance > Definition.aggroRange)
            {
                if (State != EntityState.Jumping && State != EntityState.TakingDamage) State = EntityState.Idle;
            }
            else if (State != EntityState.Attacking && State != EntityState.TakingDamage && State != EntityState.Jumping)
            {
                State = distance <= Definition.attackRange ? EntityState.Moving : EntityState.Chasing;
            }
        }

        private void FixedUpdate()
        {
            if (!IsAlive || _body == null) return;
            float dt = Time.fixedDeltaTime;
            _grounded = Time.time - _groundTime < 0.14f;

            PlayerController player = GameRoot.Instance != null ? GameRoot.Instance.Player : null;
            bool hasPlayer = player != null && player.Health != null && player.Health.IsAlive;
            float distance = hasPlayer ? Vector3.Distance(Flat(player.transform.position), Flat(transform.position)) : 999f;
            bool aggro = hasPlayer && distance <= Definition.aggroRange && _stunTimer <= 0f;

            Vector3 flatVelocity = Flat(_body.linearVelocity);
            if (flatVelocity.sqrMagnitude > 0.25f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(flatVelocity.normalized, Vector3.up), dt * 9f);
            }

            float buff = Time.time < _buffUntil ? _buffMultiplier : 1f;
            Vector3 desired;
            if (aggro)
            {
                desired = Flat(player.transform.position - transform.position).normalized;
            }
            else
            {
                _wanderTimer -= dt;
                if (_wanderTimer <= 0f || _wanderDirection.sqrMagnitude < 0.1f)
                {
                    _wanderTimer = UnityEngine.Random.Range(2.5f, 5.5f);
                    _wanderDirection = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
                }
                Vector3 fromHome = Flat(transform.position - _home);
                desired = fromHome.magnitude > 13f ? (-fromHome).normalized : _wanderDirection;
            }

            if (!_grounded)
            {
                Vector3 v = _body.linearVelocity;
                float speed = Definition.moveSpeed * buff * (aggro ? 1f : 0.6f);
                Vector3 target = desired * speed;
                v.x = Mathf.MoveTowards(v.x, target.x, dt * 7f);
                v.z = Mathf.MoveTowards(v.z, target.z, dt * 7f);
                _body.linearVelocity = v;
                return;
            }

            if (State == EntityState.Dead) return;
            if (_hopTimer > 0f) _hopTimer -= dt;
            if (_hopTimer > 0f || _stunTimer > 0f) return;

            _hopTimer = Definition.jumpInterval * UnityEngine.Random.Range(0.78f, 1.24f);
            Vector3 direction = aggro ? Flat(player.transform.position - transform.position).normalized : desired;
            if (direction.sqrMagnitude < 0.05f) direction = transform.forward;

            float hopSpeed = Definition.moveSpeed * buff * (aggro ? 1f : 0.55f);
            _body.linearVelocity = new Vector3(direction.x * hopSpeed, Definition.jumpVelocity, direction.z * hopSpeed);
            State = EntityState.Jumping;
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleGround(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            HandleGround(collision);
        }

        private void HandleGround(Collision collision)
        {
            if (collision.contactCount == 0) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.45f)
                {
                    _groundTime = Time.time;
                    return;
                }
            }
        }

        private void Attack(PlayerController player, Vector3 delta, float distance)
        {
            if (player.Health == null) return;
            Vector3 point = player.transform.position + Vector3.up * 1f;
            Vector3 direction = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            player.Health.TakeDamage(new DamageInfo(Definition.attackDamage, point, direction, gameObject, false));
            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.Impact(transform.position + direction * Definition.radius, -direction, Definition.color);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.Play3D("hit", transform.position, 0.35f, UnityEngine.Random.Range(0.85f, 1.05f));
            }
            if (_body != null)
            {
                _body.linearVelocity = new Vector3(direction.x * 2.2f, 2.6f, direction.z * 2.2f);
            }
        }

        private void TeleportNear(Vector3 playerPosition)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = UnityEngine.Random.Range(7f, 11f);
            Vector3 candidate = playerPosition + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            if (GameRoot.Instance != null && GameRoot.Instance.World != null)
            {
                candidate.y = GameRoot.Instance.World.SampleHeight(candidate.x, candidate.z) + Definition.radius + 0.5f;
            }
            VFXManager.Instance?.DeathBurst(transform.position, Definition.color);
            transform.position = candidate;
            _body.linearVelocity = Vector3.zero;
            _body.linearVelocity = new Vector3(0f, Definition.jumpVelocity * 0.8f, 0f);
            _groundTime = -10f;
            VFXManager.Instance?.PulseRing(candidate, 2.4f, Definition.color, 0.5f);
        }

        private void Summon()
        {
            if (_spawner == null) return;
            for (int i = 0; i < Definition.summonCount; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * UnityEngine.Random.Range(1.6f, 2.8f);
                Vector3 pos = transform.position + offset;
                if (GameRoot.Instance != null && GameRoot.Instance.World != null)
                {
                    pos.y = GameRoot.Instance.World.SampleHeight(pos.x, pos.z) + Definition.radius + 0.6f;
                }
                _spawner.Spawn(Definition, pos, true);
            }
            VFXManager.Instance?.PulseRing(transform.position, 4f, Definition.color, 0.7f);
            AudioManager.Instance?.Play3D("place", transform.position, 0.6f, 1.2f);
        }

        private void BuffNearbyAllies()
        {
            if (CombatRegistry.AliveEntities == null) return;
            bool anybody = false;
            for (int i = 0; i < CombatRegistry.AliveEntities.Count; i++)
            {
                VerityEntity other = CombatRegistry.AliveEntities[i];
                if (other == null || other == this || !other.IsAlive) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= 14f * 14f)
                {
                    other.ApplyBuff(Definition.buffDuration, Definition.buffMultiplier);
                    anybody = true;
                }
            }
            if (anybody)
            {
                VFXManager.Instance?.PulseRing(transform.position, 14f, Definition.color, 0.9f);
                AudioManager.Instance?.Play3D("heal", transform.position, 0.4f, 0.8f);
            }
        }

        public void ApplyBuff(float duration, float multiplier)
        {
            _buffUntil = Mathf.Max(_buffUntil, Time.time + duration);
            _buffMultiplier = Mathf.Max(1f, multiplier);
            if (_flashTimer <= 0f && _mpb != null && _bodyRenderer != null)
            {
                _mpb.SetColor("_BaseColor", Color.Lerp(Definition.color, Color.white, 0.35f));
                _mpb.SetColor("_Color", Color.Lerp(Definition.color, Color.white, 0.35f));
                _bodyRenderer.SetPropertyBlock(_mpb);
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || info.amount <= 0f) return;

            Health -= info.amount;
            _flashTimer = 0.12f;
            _stunTimer = Mathf.Min(0.16f, _stunTimer + 0.04f);
            State = EntityState.TakingDamage;

            if (_mpb != null && _bodyRenderer != null)
            {
                _mpb.SetColor("_BaseColor", new Color(1f, 0.96f, 0.82f, 1f));
                _mpb.SetColor("_Color", new Color(1f, 0.96f, 0.82f, 1f));
                _bodyRenderer.SetPropertyBlock(_mpb);
            }

            if (_body != null)
            {
                Vector3 push = Flat(info.direction);
                if (push.sqrMagnitude > 0.001f) _body.linearVelocity += push.normalized * 1.1f;
            }

            if (info.fromPlayer)
            {
                VFXManager.Instance?.ConfirmHit();
                if (Time.time - _lastHitSound > 0.07f)
                {
                    _lastHitSound = Time.time;
                    AudioManager.Instance?.Play3D("hit", info.point, 0.42f, UnityEngine.Random.Range(0.9f, 1.08f));
                }
            }

            if (Health <= 0f) Die();
        }

        private void Die()
        {
            if (State == EntityState.Dead) return;
            State = EntityState.Dead;
            Health = 0f;
            _deathTimer = 1.05f;
            CombatRegistry.Unregister(this);

            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.isKinematic = true;
            }
            if (_collider != null) _collider.enabled = false;

            VFXManager.Instance?.DeathBurst(transform.position, Definition.color);
            AudioManager.Instance?.Play3D("kill", transform.position, 0.65f, UnityEngine.Random.Range(0.85f, 1.1f));

            if (Definition.splitsOnDeath && !Definition.mini && _spawner != null)
            {
                for (int i = 0; i < Definition.splitCount; i++)
                {
                    float angle = (360f / Mathf.Max(1, Definition.splitCount)) * i + UnityEngine.Random.Range(-12f, 12f);
                    Vector3 offset = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * UnityEngine.Random.Range(1.2f, 2f);
                    Vector3 pos = transform.position + offset;
                    pos.y = GameRoot.Instance != null && GameRoot.Instance.World != null
                        ? GameRoot.Instance.World.SampleHeight(pos.x, pos.z) + Definition.radius * 0.6f + 0.6f
                        : pos.y;
                    _spawner.Spawn(Definition, pos, true);
                }
            }

            if (Definition.leavesSlowZone)
            {
                SlowZone.Create(transform.position, Definition.slowZoneRadius, Definition.slowZoneDuration);
            }

            if (GameRoot.Instance != null)
            {
                GameRoot.Instance.OnEntityKilled(this);
            }

            if (!Definition.noReward && UnityEngine.Random.value < 0.18f)
            {
                HealthOrb.Spawn(transform.position + Vector3.up * 0.5f);
            }
        }

        private void UpdateDeath(float dt)
        {
            _deathTimer -= dt;
            if (_visual != null)
            {
                float scale = Mathf.Clamp01(_deathTimer / 1.05f);
                _visual.localScale = Vector3.one * scale;
                _visual.Rotate(Vector3.forward, 540f * dt, Space.Self);
            }
            if (_deathTimer <= 0f)
            {
                if (_spawner != null) _spawner.Release(this);
                else gameObject.SetActive(false);
            }
        }

        private static Vector3 Flat(Vector3 value)
        {
            value.y = 0f;
            return value;
        }
    }
}
