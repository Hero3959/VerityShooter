using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Utils;
using VerityShooter.World;

namespace VerityShooter.Entities
{
    /// <summary>
    /// Pools entities per definition and spawns roaming waves around the player.
    /// The original game continuously repopulated its arena; this keeps a similar
    /// rhythm while capping the live count for integrated-GPU hardware.
    /// </summary>
    public class EntitySpawner : MonoBehaviour
    {
        public static EntitySpawner Instance { get; private set; }

        public bool RunActive { get; private set; }
        public int AliveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _active.Count; i++)
                {
                    if (_active[i] != null && _active[i].IsAlive) count++;
                }
                return count;
            }
        }

        private Transform _root;
        private readonly Dictionary<EntityDefinition, SimplePool<VerityEntity>> _pools =
            new Dictionary<EntityDefinition, SimplePool<VerityEntity>>();
        private readonly Dictionary<EntityDefinition, EntityDefinition> _minis =
            new Dictionary<EntityDefinition, EntityDefinition>();
        private readonly List<VerityEntity> _active = new List<VerityEntity>();

        private float _waveTimer;
        private int _maxAlive = 18;
        private int _waveIndex;

        public static EntitySpawner Create(Transform parent)
        {
            GameObject go = new GameObject("Entities");
            go.transform.SetParent(parent, false);
            EntitySpawner spawner = go.AddComponent<EntitySpawner>();
            spawner._root = go.transform;
            Instance = spawner;
            return spawner;
        }

        public void SetRunActive(bool active)
        {
            RunActive = active;
            if (!active)
            {
                ClearAll();
            }
            else
            {
                _waveTimer = 3.5f;
                _waveIndex = 0;
                RefreshLimits();
            }
        }

        private void RefreshLimits()
        {
            switch (QualityManager.Current)
            {
                case GameQuality.Low:
                    _maxAlive = 11;
                    break;
                case GameQuality.High:
                    _maxAlive = 27;
                    break;
                default:
                    _maxAlive = 18;
                    break;
            }
        }

        public void SpawnInitial(Vector3 center, int count)
        {
            if (!RunActive) return;
            for (int i = 0; i < count; i++)
            {
                EntityDefinition definition = PickKind(i);
                Vector3 position = FindSpawnPosition(center, 15f, 34f);
                Spawn(definition, position);
            }
        }

        public VerityEntity Spawn(EntityDefinition definition, Vector3 position, bool mini = false)
        {
            if (definition == null) return null;
            if (mini) definition = MiniFor(definition);

            SimplePool<VerityEntity> pool;
            if (!_pools.TryGetValue(definition, out pool))
            {
                EntityDefinition captured = definition;
                pool = new SimplePool<VerityEntity>(() => EntityFactory.Create(captured, this, _root), _root, 0);
                _pools[definition] = pool;
            }

            VerityEntity entity = pool.Get();
            entity.Activate(position);
            _active.Add(entity);
            return entity;
        }

        public void Release(VerityEntity entity)
        {
            if (entity == null) return;
            _active.Remove(entity);
            SimplePool<VerityEntity> pool;
            if (entity.Definition != null && _pools.TryGetValue(entity.Definition, out pool))
            {
                entity.Deactivate();
                pool.Release(entity);
            }
            else
            {
                entity.Deactivate();
            }
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                VerityEntity entity = _active[i];
                if (entity == null) continue;
                SimplePool<VerityEntity> pool;
                if (entity.Definition != null && _pools.TryGetValue(entity.Definition, out pool))
                {
                    entity.Deactivate();
                    pool.Release(entity);
                }
                else
                {
                    entity.Deactivate();
                }
            }
            _active.Clear();
            CombatRegistry.Clear();
        }

        private EntityDefinition MiniFor(EntityDefinition definition)
        {
            EntityDefinition mini;
            if (_minis.TryGetValue(definition, out mini) && mini != null) return mini;

            mini = Instantiate(definition);
            mini.name = definition.name + "_Mini";
            mini.displayName = definition.displayName + " mini";
            mini.mini = true;
            mini.maxHealth = Mathf.Max(8f, definition.maxHealth * 0.32f);
            mini.radius = Mathf.Max(0.18f, definition.radius * 0.58f);
            mini.moveSpeed = definition.moveSpeed * 1.3f;
            mini.jumpVelocity = definition.jumpVelocity * 0.92f;
            mini.jumpInterval = definition.jumpInterval * 0.8f;
            mini.attackDamage = definition.attackDamage * 0.5f;
            mini.aggroRange = definition.aggroRange + 4f;
            mini.score = 0;
            mini.noReward = true;
            mini.splitsOnDeath = false;
            mini.leavesSlowZone = false;
            mini.canTeleport = false;
            mini.canSummon = false;
            mini.buffsAllies = false;
            _minis[definition] = mini;
            return mini;
        }

        private EntityDefinition PickKind(int index)
        {
            int kills = GameRoot.Instance != null && GameRoot.Instance.Session != null
                ? GameRoot.Instance.Session.Kills
                : 0;
            float roll = Random.value;
            if (kills < 3)
            {
                if (roll < 0.7f) return GameContent.GetEntity(EntityKind.Yellow);
                return GameContent.GetEntity(EntityKind.Red);
            }

            if (roll < 0.46f) return GameContent.GetEntity(EntityKind.Yellow);
            if (roll < 0.66f) return GameContent.GetEntity(EntityKind.Red);
            if (roll < 0.79f) return GameContent.GetEntity(EntityKind.Green);
            if (roll < 0.89f) return GameContent.GetEntity(EntityKind.Blue);
            if (roll < 0.96f) return GameContent.GetEntity(EntityKind.Purple);
            return GameContent.GetEntity(EntityKind.Orange);
        }

        private void Update()
        {
            // WaveDirector owns spawn timing; the spawner only keeps the alive list clean.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null) _active.RemoveAt(i);
            }
        }

        public Vector3 FindSpawnPosition(Vector3 center, float minRadius, float maxRadius)
        {
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(minRadius, maxRadius);
                float x = center.x + Mathf.Cos(angle) * radius;
                float z = center.z + Mathf.Sin(angle) * radius;
                if (GameRoot.Instance == null || GameRoot.Instance.World == null) continue;

                WorldBuilder world = GameRoot.Instance.World;
                if (!world.IsInsideWorld(x, z, 12f)) continue;
                Vector3 candidate = new Vector3(x, 0f, z);
                if (world.IsInBossArena(candidate, 8f)) continue;
                float height = world.SampleHeight(x, z);
                if (height < -40f) continue;
                return new Vector3(x, height + 1.4f, z);
            }

            return center + Vector3.up * 2f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
