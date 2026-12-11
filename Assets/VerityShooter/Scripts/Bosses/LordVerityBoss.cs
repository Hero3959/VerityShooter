using System;
using UnityEngine;
using UnityEngine.Rendering;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Entities;
using VerityShooter.Player;
using VerityShooter.Utils;
using VerityShooter.World;

namespace VerityShooter.Bosses
{
    /// <summary>
    /// Lord Verity: a flying horror that orbits the player, drops bombs, summons minions
    /// and slams the ground with shockwaves. Uses the Sketchfab model when installed,
    /// otherwise a clearly documented in-engine placeholder.
    /// </summary>
    public class LordVerityBoss : MonoBehaviour, IDamageable
    {
        public const float MaxHealth = 900f;

        public float Health { get; private set; }
        public bool IsAlive => !_dying && Health > 0f;
        public Transform Transform => transform;
        public float HealthFraction => Mathf.Clamp01(Health / MaxHealth);
        public bool UsedRealModel { get; private set; }

        private Transform _visual;
        private Transform _leftHand;
        private Transform _rightHand;
        private Transform _aura;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private SphereCollider _collider;
        private Rigidbody _body;

        private float _orbitAngle;
        private float _bombTimer = 4f;
        private float _summonTimer = 12f;
        private float _shockCooldown = 4f;
        private float _shockCharge;
        private Vector3 _shockPoint;
        private float _flashTimer;
        private float _lastHitSound;
        private float _enragedPulse;
        private bool _enraged;
        private bool _summoned70;
        private bool _summoned40;
        private bool _summoned15;
        private bool _dying;
        private float _deathTimer;
        private float _explosionTimer;
        private bool _reportedDeath;
        private Vector3 _hoverVelocity;

        public static LordVerityBoss Create(Vector3 position)
        {
            GameObject go = new GameObject("LORD VERITY");
            go.transform.position = position;
            LordVerityBoss boss = go.AddComponent<LordVerityBoss>();
            boss.Build();
            boss.Health = MaxHealth;
            return boss;
        }

        private void Build()
        {
            _body = gameObject.AddComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.constraints = RigidbodyConstraints.FreezeAll;

            _collider = gameObject.AddComponent<SphereCollider>();
            _collider.radius = 3f;
            _collider.center = Vector3.zero;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            bool realModel;
            GameObject imported = BossModelLoader.TryInstantiate(_visual, out realModel);
            UsedRealModel = realModel && imported != null;
            Debug.Log("[LordVerityBoss] Real model used=" + UsedRealModel + " imported=" + (imported != null));
            if (!UsedRealModel) BuildPlaceholder();

            _renderers = _visual.GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            GameObject lightGo = new GameObject("Boss Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.7f, 0.35f, 1f);
            light.range = 16f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;

            // Holographic aura ring вЂ” makes the boss clearly visible even if the
            // model is partially occluded or scaling is off.
            GameObject auraGo = new GameObject("BossAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = Vector3.zero;
            MeshFilter auraFilter = auraGo.AddComponent<MeshFilter>();
            auraFilter.sharedMesh = MeshFactory.CreateRing(0.5f, 1f, 64);
            MeshRenderer auraRenderer = auraGo.AddComponent<MeshRenderer>();
            auraRenderer.sharedMaterial = MaterialFactory.UniqueTransparent(new Color(0.75f, 0.35f, 1f, 0.35f));
            auraRenderer.shadowCastingMode = ShadowCastingMode.Off;
            auraRenderer.receiveShadows = false;
            _aura = auraGo.transform;

            _orbitAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void BuildPlaceholder()
        {
            Color skin = new Color(0.96f, 0.81f, 0.16f);
            Material skinMat = MaterialFactory.Lit("boss_skin", skin, 0.35f);
            MaterialFactory.SetEmission(skinMat, skin, 0.16f);
            Material crownMat = MaterialFactory.Lit("boss_crown", new Color(0.95f, 0.74f, 0.18f), 0.75f, 0.5f);
            MaterialFactory.SetEmission(crownMat, new Color(1f, 0.7f, 0.2f), 0.3f);
            Material capeMat = MaterialFactory.Lit("boss_cape", new Color(0.22f, 0.08f, 0.32f), 0.25f);

            GameObject body = new GameObject("Body");
            body.transform.SetParent(_visual, false);
            body.transform.localScale = Vector3.one * 2.35f;
            MeshFilter bodyFilter = body.AddComponent<MeshFilter>();
            bodyFilter.sharedMesh = EntityFactory.Sphere;
            MeshRenderer bodyRenderer = body.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = skinMat;
            bodyRenderer.receiveShadows = true;

            GameObject face = new GameObject("Face");
            face.transform.SetParent(_visual, false);
            face.transform.localScale = Vector3.one * 2.38f;
            face.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            MeshFilter faceFilter = face.AddComponent<MeshFilter>();
            faceFilter.sharedMesh = EntityFactory.FaceCap;
            MeshRenderer faceRenderer = face.AddComponent<MeshRenderer>();
            faceRenderer.sharedMaterial = MaterialFactory.TexturedLit("boss_face",
                TextureFactory.FaceTexture(new Color(1f, 0.86f, 0.18f)), Color.white, 0.2f);

            Mesh cone = MeshFactory.CreateCone(0.34f, 0.95f, 7, true);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject spike = new GameObject("Crown_" + i);
                spike.transform.SetParent(_visual, false);
                spike.transform.localPosition = dir * 1.5f + Vector3.up * 2.05f;
                spike.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f) *
                                                Quaternion.Euler(14f, 0f, 0f);
                spike.transform.localScale = Vector3.one;
                MeshFilter filter = spike.AddComponent<MeshFilter>();
                filter.sharedMesh = cone;
                MeshRenderer renderer = spike.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = crownMat;
            }

            GameObject cape = new GameObject("Cape");
            cape.transform.SetParent(_visual, false);
            cape.transform.localPosition = new Vector3(0f, -1.9f, -1.55f);
            MeshFilter capeFilter = cape.AddComponent<MeshFilter>();
            capeFilter.sharedMesh = MeshFactory.CreateCylinder(2.25f, 0.45f, 3.4f, 14, true, false);
            MeshRenderer capeRenderer = cape.AddComponent<MeshRenderer>();
            capeRenderer.sharedMaterial = capeMat;

            _leftHand = BuildHand(new Vector3(-2.55f, -0.15f, 0.35f), -1f, skinMat, crownMat);
            _rightHand = BuildHand(new Vector3(2.55f, -0.15f, 0.35f), 1f, skinMat, crownMat);

            GameObject auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(_visual, false);
            auraGo.transform.localPosition = new Vector3(0f, -2.75f, 0f);
            auraGo.transform.localScale = new Vector3(3.3f, 1f, 3.3f);
            MeshFilter auraFilter = auraGo.AddComponent<MeshFilter>();
            auraFilter.sharedMesh = MeshFactory.CreateRing(0.5f, 1f, 48);
            MeshRenderer auraRenderer = auraGo.AddComponent<MeshRenderer>();
            auraRenderer.sharedMaterial = MaterialFactory.UniqueTransparent(new Color(0.68f, 0.32f, 1f, 0.38f));
            auraRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            auraRenderer.receiveShadows = false;
            _aura = auraGo.transform;
        }

        private Transform BuildHand(Vector3 position, float side, Material skin, Material claw)
        {
            GameObject hand = new GameObject("Hand");
            hand.transform.SetParent(_visual, false);
            hand.transform.localPosition = position;

            GameObject palm = new GameObject("Palm");
            palm.transform.SetParent(hand.transform, false);
            palm.transform.localScale = new Vector3(0.62f, 0.5f, 0.62f);
            MeshFilter palmFilter = palm.AddComponent<MeshFilter>();
            palmFilter.sharedMesh = EntityFactory.Sphere;
            MeshRenderer palmRenderer = palm.AddComponent<MeshRenderer>();
            palmRenderer.sharedMaterial = skin;

            Mesh cone = MeshFactory.CreateCone(0.13f, 0.75f, 6, true);
            for (int i = 0; i < 3; i++)
            {
                GameObject finger = new GameObject("Finger_" + i);
                finger.transform.SetParent(hand.transform, false);
                finger.transform.localPosition = new Vector3((i - 1) * 0.3f * side, -0.5f, 0.25f);
                finger.transform.localRotation = Quaternion.Euler(160f, 0f, 0f);
                MeshFilter filter = finger.AddComponent<MeshFilter>();
                filter.sharedMesh = cone;
                MeshRenderer renderer = finger.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = claw;
            }
            return hand.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _renderers != null)
                {
                    for (int i = 0; i < _renderers.Length; i++)
                    {
                        if (_renderers[i] != null) _renderers[i].SetPropertyBlock(null);
                    }
                }
            }

            if (_aura != null) _aura.Rotate(Vector3.up, 28f * dt, Space.Self);

            if (_dying)
            {
                UpdateDeath(dt);
                return;
            }

            GameRoot game = GameRoot.Instance;
            PlayerController player = game != null ? game.Player : null;

            if (player != null && player.Health != null && player.Health.IsAlive)
            {
                Vector3 playerPosition = player.transform.position;
                _orbitAngle += dt * (_enraged ? 0.42f : 0.26f);
                Vector3 desired = playerPosition +
                                  new Vector3(Mathf.Cos(_orbitAngle), 0f, Mathf.Sin(_orbitAngle)) * (_enraged ? 9f : 12f) +
                                  Vector3.up * (6f + Mathf.Sin(Time.time * 1.7f) * 1f);

                if (game.World != null)
                {
                    float ground = game.World.SampleHeight(desired.x, desired.z);
                    if (desired.y < ground + 5.5f) desired.y = ground + 5.5f;
                    desired.x = Mathf.Clamp(desired.x, -WorldBuilder.HalfSize + 15f, WorldBuilder.HalfSize - 15f);
                    desired.z = Mathf.Clamp(desired.z, -WorldBuilder.HalfSize + 15f, WorldBuilder.HalfSize - 15f);
                }
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref _hoverVelocity, 1.05f);

                Vector3 look = playerPosition - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.1f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(look.normalized, Vector3.up), dt * 4.5f);
                }

                UpdateAttacks(player, playerPosition, dt);
            }

            if (_visual != null)
            {
                // Procedural idle animation (model has no skeleton)
                float t = Time.time;
                float bob = Mathf.Sin(t * 2.1f) * 0.18f;
                _visual.localPosition = new Vector3(0f, bob, 0f);
                if (_enraged)
                {
                    _enragedPulse += dt * 8f;
                    float s = 1f + Mathf.Sin(_enragedPulse) * 0.04f;
                    _visual.localScale = new Vector3(s, s, s);
                }
            }
            if (_leftHand != null)
            {
                _leftHand.localPosition = new Vector3(-2.55f, -0.15f + Mathf.Sin(Time.time * 2.4f) * 0.2f, 0.35f);
                _rightHand.localPosition = new Vector3(2.55f, -0.15f + Mathf.Sin(Time.time * 2.4f + 1.4f) * 0.2f, 0.35f);
            }
        }

        private void UpdateAttacks(PlayerController player, Vector3 playerPosition, float dt)
        {
            if (_shockCharge > 0f)
            {
                _shockCharge -= dt;
                if (_shockCharge <= 0f) DetonateShockwave(player);
            }

            _bombTimer -= dt;
            if (_bombTimer <= 0f)
            {
                _bombTimer = _enraged ? 2.7f : 4.3f;
                BombVolley(player, playerPosition);
            }

            _summonTimer -= dt;
            if (_summonTimer <= 0f && Health < MaxHealth * 0.55f)
            {
                _summonTimer = _enraged ? 11f : 15f;
                SpawnMinions(1);
            }

            _shockCooldown -= dt;
            float horizontal = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(playerPosition.x, 0f, playerPosition.z));
            if (_shockCooldown <= 0f && _shockCharge <= 0f && horizontal < 10f)
            {
                _shockCooldown = 7.5f;
                _shockCharge = 1.05f;
                _shockPoint = new Vector3(transform.position.x, playerPosition.y, transform.position.z);
                VFXManager.Instance?.PulseRing(_shockPoint, 11f, new Color(0.75f, 0.35f, 1f, 0.5f), 1.0f);
                AudioManager.Instance?.Play3D("shockwave", transform.position, 1f, 0.85f);
            }

            if (!_enraged && Health < MaxHealth * 0.35f)
            {
                _enraged = true;
                AudioManager.Instance?.Play3D("roar", transform.position, 1f, 0.9f);
                if (GameRoot.Instance != null)
                {
                    GameRoot.Instance.Notify("Р›РѕСЂРґ Р’РµСЂРёС‚Рё РІ СЏСЂРѕСЃС‚Рё!", 3f);
                    GameRoot.Instance.ShakeCamera(0.8f, 0.8f);
                }
            }

            if (!_summoned70 && Health < MaxHealth * 0.7f) { _summoned70 = true; SpawnMinions(2); }
            if (!_summoned40 && Health < MaxHealth * 0.4f) { _summoned40 = true; SpawnMinions(2); }
            if (!_summoned15 && Health < MaxHealth * 0.15f) { _summoned15 = true; SpawnMinions(3); }
        }

        private void BombVolley(PlayerController player, Vector3 playerPosition)
        {
            int count = _enraged ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 from = transform.position + Vector3.down * 1.2f + UnityEngine.Random.insideUnitSphere * 0.8f;
                Vector3 target = playerPosition + UnityEngine.Random.insideUnitSphere * 1.8f;
                target.y = playerPosition.y + 0.1f;
                float time = 2.1f + UnityEngine.Random.Range(-0.2f, 0.3f);
                Vector3 delta = target - from;
                Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
                Vector3 velocity = horizontal / time;
                velocity.y = (delta.y + 0.5f * 9.81f * time * time) / time;
                Bomb.Launch(from, velocity, 5f, _enraged ? 22f : 18f);
            }
            AudioManager.Instance?.Play3D("boss_bomb", transform.position, 0.9f, UnityEngine.Random.Range(0.85f, 1f));
        }

        private void DetonateShockwave(PlayerController player)
        {
            VFXManager.Instance?.Explosion(_shockPoint, 11f, new Color(0.72f, 0.32f, 1f));
            AudioManager.Instance?.Play3D("explosion", _shockPoint, 1f, 0.8f);
            if (GameRoot.Instance != null) GameRoot.Instance.ShakeCamera(1.5f, 1f);
            if (player != null && player.Health != null && player.Health.IsAlive)
            {
                Vector3 delta = player.transform.position - _shockPoint;
                delta.y = 0f;
                if (delta.magnitude <= 11f)
                {
                    player.Health.TakeDamage(new DamageInfo(_enraged ? 26f : 20f, _shockPoint,
                        delta.normalized, gameObject, false, true));
                }
            }
        }

        private void SpawnMinions(int count)
        {
            GameRoot game = GameRoot.Instance;
            if (game == null || game.Spawner == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * UnityEngine.Random.Range(6f, 11f);
                Vector3 position = transform.position + offset;
                if (game.World != null) position.y = game.World.SampleHeight(position.x, position.z) + 1.2f;
                game.Spawner.Spawn(GameContent.GetEntity(EntityKind.Green), position, true);
            }
            VFXManager.Instance?.PulseRing(transform.position, 7f, new Color(0.5f, 0.9f, 0.3f), 0.8f);
            AudioManager.Instance?.Play3D("place", transform.position, 0.7f, 0.7f);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || info.amount <= 0f) return;
            Health = Mathf.Max(0f, Health - info.amount);
            _flashTimer = 0.1f;
            if (_renderers != null && _mpb != null)
            {
                _mpb.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f, 1f));
                _mpb.SetColor("_Color", new Color(1f, 0.95f, 0.85f, 1f));
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_mpb);
                }
            }
            if (info.fromPlayer) VFXManager.Instance?.ConfirmHit();
            if (Time.time - _lastHitSound > 0.08f)
            {
                _lastHitSound = Time.time;
                AudioManager.Instance?.Play3D("hit", info.point, 0.5f, UnityEngine.Random.Range(0.6f, 0.75f));
            }
            if (Health <= 0f) Die();
        }

        private void Die()
        {
            if (_dying) return;
            _dying = true;
            _deathTimer = 3.2f;
            _collider.enabled = false;
            if (_body != null) _body.isKinematic = true;
            AudioManager.Instance?.Play3D("roar", transform.position, 1f, 0.7f);
            if (GameRoot.Instance != null) GameRoot.Instance.ShakeCamera(1f, 1.2f);
        }

        private void UpdateDeath(float dt)
        {
            _deathTimer -= dt;
            _explosionTimer -= dt;
            if (_visual != null)
            {
                _visual.Rotate(Vector3.forward, 70f * dt, Space.Self);
                float s = Mathf.Clamp01(_deathTimer / 3.2f);
                _visual.localScale = new Vector3(1f + (1f - s) * 0.35f, s, 1f + (1f - s) * 0.35f);
                transform.position += Vector3.down * dt * 1.1f;
            }
            if (_explosionTimer <= 0f)
            {
                _explosionTimer = 0.18f;
                Vector3 point = transform.position + UnityEngine.Random.insideUnitSphere * 2.8f;
                VFXManager.Instance?.Explosion(point, UnityEngine.Random.Range(2f, 4f),
                    new Color(1f, 0.65f, 0.15f));
                AudioManager.Instance?.Play3D("explosion", point, 0.65f, UnityEngine.Random.Range(0.8f, 1.1f));
            }
            if (_deathTimer <= 0f && !_reportedDeath)
            {
                _reportedDeath = true;
                VFXManager.Instance?.Explosion(transform.position, 9f, new Color(1f, 0.7f, 0.2f));
                AudioManager.Instance?.Play3D("explosion", transform.position, 1.1f, 0.7f);
                if (GameRoot.Instance != null) GameRoot.Instance.OnBossDefeated();
                Destroy(gameObject, 0.1f);
            }
        }

        private void OnDestroy()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Boss == this)
            {
                // GameRoot clears the reference in OnBossDefeated.
            }
        }
    }
}


