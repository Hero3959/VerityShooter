using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Entities;

namespace VerityShooter.Core
{
    /// <summary>State of the endless wave loop.</summary>
    public enum WaveState
    {
        Intermission,
        Spawning,
        Fighting,
        Boss,
        Complete
    }

    /// <summary>
    /// Endless wave director: builds waves from <see cref="WaveConfig"/>, spawns them through the
    /// entity spawner and closes waves when the arena is clear again.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        public static WaveDirector Instance { get; private set; }

        public static WaveDirector Create(Transform parent)
        {
            GameObject go = new GameObject("WaveDirector");
            go.transform.SetParent(parent, false);
            WaveDirector director = go.AddComponent<WaveDirector>();
            director.Build();
            Instance = director;
            return director;
        }

        private void Build()
        {
            _config = GameContent.Waves;
        }

        private GameRoot _game;
        private WaveConfig _config;

        public int Wave => _wave;
        public WaveState State => _state;
        public int WaveKills { get; private set; }
        public int WaveTotal { get; private set; }

        public const int FinalBossWave = 10;

        private int _wave;
        private WaveState _state;
        private float _timer;
        private List<EntityDefinition> _queue = new List<EntityDefinition>();
        private bool _active;
        private int _bossWave;

        private void OnEnable()
        {
            if (_game == null) _game = GameRoot.Instance;
        }

        public void BeginRun()
        {
            _active = true;
            _wave = 0;
            WaveKills = 0;
            WaveTotal = 0;
            _queue.Clear();
            _state = WaveState.Intermission;
            _timer = 2f;
        }

        public void BeginAfterBoss()
        {
            _wave++;
            WaveKills = 0;
            WaveTotal = 0;
            _queue.Clear();
            _state = WaveState.Intermission;
            _timer = 2f;
        }

        private void Update()
        {
            if (!_active) return;
            if (_game == null) _game = GameRoot.Instance;
            if (_game == null || _game.State != GameState.Playing) return;

            float dt = Time.deltaTime;
            switch (_state)
            {
                case WaveState.Intermission:
                    _timer -= dt;
                    if (_timer <= 0f) BeginWave();
                    break;

                case WaveState.Spawning:
                    if (_queue.Count == 0 && AliveCount() == 0)
                    {
                        _state = WaveState.Fighting;
                    }
                    if (_queue.Count > 0)
                    {
                        _timer -= dt;
                        if (_timer <= 0f)
                        {
                            EntityDefinition next = _queue[0];
                            _queue.RemoveAt(0);
                            SpawnNext(next);
                        }
                    }
                    break;

                case WaveState.Fighting:
                    if (AliveCount() == 0)
                    {
                        CompleteWave();
                    }
                    break;

                case WaveState.Boss:
                    if (_game.Boss == null || !_game.Boss.IsAlive)
                    {
                        CompleteWave();
                    }
                    break;
            }
        }

        private int AliveCount()
        {
            return _game != null && _game.Spawner != null ? _game.Spawner.AliveCount : 0;
        }

        private void BeginWave()
        {
            _wave++;
            WaveKills = 0;
            WaveTotal = 0;
            _queue.Clear();

            if (_wave % Mathf.Max(1, _config != null ? _config.bossEvery : 10) == 0)
            {
                _state = WaveState.Boss;
                _game.Notify("БОСС: волна " + _wave + " — пробудился Лорд Верити!", 6f);
                _game.StartBoss();
                return;
            }

            WaveTotal = PlanWave(_wave);
            _state = WaveState.Spawning;
            _timer = 0.8f;
            _game.Notify("Волна " + _wave + " началась!", 3.2f);
        }

        private int PlanWave(int wave)
        {
            int baseCount = _config != null ? _config.firstWaveBaseCount : 6;
            int growth = _config != null ? _config.countGrowthPerWave : 2;
            int eliteEvery = _config != null ? _config.eliteEvery : 5;
            int total = Mathf.Max(1, baseCount + (wave - 1) * growth);
            WaveTotal = total;
            bool eliteWave = wave > 0 && wave % Mathf.Max(1, eliteEvery) == 0;
            int eliteCount = eliteWave ? Mathf.Max(1, Mathf.RoundToInt((float)total * 0.2f)) : 0;

            _queue.Clear();
            for (int i = 0; i < total; i++)
            {
                EntityKind kind = PickKind(wave, i, eliteWave, eliteCount);
                EntityDefinition definition = GameContent.GetEntity(kind);
                if (eliteWave && definition != null) definition = EliteFor(definition);
                _queue.Add(definition);
            }
            return total;
        }

        private EntityKind PickKind(int wave, int index, bool eliteWave, int eliteCount)
        {
            if (wave <= 1) return index % 4 < 3 ? EntityKind.Yellow : EntityKind.Red;
            if (wave == 2) return index % 5 < 3 ? EntityKind.Yellow : EntityKind.Red;
            if (wave == 3) return index % 10 < 4 ? EntityKind.Yellow : (index % 10 < 8 ? EntityKind.Red : EntityKind.Green);
            if (wave == 4) return index % 12 < 5 ? EntityKind.Yellow : (index % 12 < 8 ? EntityKind.Red : EntityKind.Blue);
            if (wave == 5) return index % 20 < 8 ? EntityKind.Yellow : (index % 20 < 12 ? EntityKind.Red : EntityKind.Heavy);
            if (wave == 6) return index % 30 < 10 ? EntityKind.Yellow : (index % 30 < 15 ? EntityKind.Green : (index % 30 < 22 ? EntityKind.Red : EntityKind.Purple));
            if (wave == 7) return index % 40 < 12 ? EntityKind.Yellow : (index % 40 < 20 ? EntityKind.Red : (index % 40 < 28 ? EntityKind.Green : (index % 40 < 36 ? EntityKind.Blue : EntityKind.Orange)));
            if (wave == 8) return index % 50 < 14 ? EntityKind.Yellow : (index % 50 < 24 ? EntityKind.Red : (index % 50 < 34 ? EntityKind.Green : (index % 50 < 42 ? EntityKind.Blue : EntityKind.Heavy)));
            if (wave == 9) return index % 60 < 16 ? EntityKind.Yellow : (index % 60 < 28 ? EntityKind.Red : (index % 60 < 40 ? EntityKind.Purple : EntityKind.Orange));
            return index % 80 < 18 ? EntityKind.Yellow : (index % 80 < 32 ? EntityKind.Red : (index % 80 < 46 ? EntityKind.Green : (index % 80 < 60 ? EntityKind.Blue : EntityKind.Purple)));
        }

        private EntityDefinition EliteFor(EntityDefinition definition)
        {
            if (definition == null) return null;
            EntityDefinition elite = ScriptableObject.CreateInstance<EntityDefinition>();
            elite.name = definition.name + " Elite";
            elite.displayName = definition.displayName + " Elite";
            elite.kind = definition.kind;
            elite.color = definition.color;
            elite.maxHealth = definition.maxHealth * 2.4f;
            elite.radius = definition.radius * 1.25f;
            elite.moveSpeed = definition.moveSpeed * 1.15f;
            elite.jumpVelocity = definition.jumpVelocity * 0.9f;
            elite.jumpInterval = definition.jumpInterval;
            elite.aggroRange = definition.aggroRange * 1.15f;
            elite.attackRange = definition.attackRange * 1.05f;
            elite.attackDamage = definition.attackDamage * 1.4f;
            elite.attackCooldown = definition.attackCooldown;
            elite.score = definition.score * 2;
            elite.mini = definition.mini;
            elite.noReward = definition.noReward;
            elite.elite = true;
            elite.splitsOnDeath = false;
            elite.leavesSlowZone = false;
            elite.canTeleport = false;
            elite.canSummon = false;
            elite.buffsAllies = false;
            return elite;
        }

        private void SpawnNext(EntityDefinition definition)
        {
            Vector3 center = _game != null && _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            Vector3 position = _game != null && _game.Spawner != null ? _game.Spawner.FindSpawnPosition(center, 18f, 42f) : center;
            _game.Spawner.Spawn(definition, position, false);
        }

        private void CompleteWave()
        {
            _state = WaveState.Complete;
            _game.Session.AddScore(_wave * 100);
            _game.Save.bestWave = Mathf.Max(_game.Save.bestWave, _wave);
            _game.Save.totalKills += _game.Session.Kills;
            _game.Notify("Волна " + _wave + " побеждена!", 3.4f);
            if (_game.Player != null && _game.Player.Health != null) _game.Player.Health.Heal(6f);
            _state = WaveState.Intermission;
            _timer = _config != null ? _config.intermissionSeconds : 6f;
        }

        public void OnEntityKilled(VerityEntity entity)
        {
            if (entity == null) return;
            if (entity.IsMini) return;
            WaveKills++;
        }

        public bool BossWave => _wave > 0 && _wave % Mathf.Max(1, _config != null ? _config.bossEvery : 10) == 0;

        public void StartBossNow()
        {
            if (State != WaveState.Intermission) return;
            _state = WaveState.Boss;
            _bossWave = _wave;
            _game?.StartBoss();
        }

        public bool OnBossDefeated()
        {
            if (_state != WaveState.Boss) return false;
            _state = WaveState.Complete;
            bool final = _bossWave == FinalBossWave;
            if (!final)
            {
                _state = WaveState.Intermission;
                _timer = _config != null ? _config.intermissionSeconds : 6f;
                if (_game != null) _game.Session.AddScore(5000);
            }
            return final;
        }

        public void BeginFromNext()
        {
            _wave++;
            _state = WaveState.Intermission;
            _timer = 2f;
        }

        public void ContinueAfterBoss()
        {
            _wave++;
            _state = WaveState.Intermission;
            _timer = 2f;
        }

        public void Stop()
        {
            _active = false;
            _state = WaveState.Complete;
            _queue.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
