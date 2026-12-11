using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Utils;

namespace VerityShooter.Player
{
    /// <summary>
    /// The three shop items from the original game: cola speed boost, deployable turret
    /// and healing station. Each is permanently unlocked in the armory and then gated
    /// by a cooldown / deployment limit during a run.
    /// </summary>
    public class PlayerAbilities : MonoBehaviour
    {
        private PlayerController _player;
        private Transform _root;
        private float _colaTime;
        private float _colaCooldown;
        private float _turretCooldown;
        private float _healCooldown;
        private readonly List<Turret> _turrets = new List<Turret>();
        private readonly List<HealStation> _stations = new List<HealStation>();
        private bool _initialised;

        public void Initialize(PlayerController player)
        {
            _player = player;
            _root = new GameObject("Deployed Abilities").transform;
            if (GameRoot.Instance != null) _root.SetParent(GameRoot.Instance.transform, false);
            _initialised = true;
        }

        private void Update()
        {
            if (!_initialised || _player == null) return;
            GameRoot game = GameRoot.Instance;
            if (game == null || game.State != GameState.Playing || !_player.ControlsEnabled) return;
            if (_player.Health == null || !_player.Health.IsAlive) return;

            float dt = Time.deltaTime;
            if (_colaCooldown > 0f) _colaCooldown -= dt;
            if (_turretCooldown > 0f) _turretCooldown -= dt;
            if (_healCooldown > 0f) _healCooldown -= dt;
            if (_colaTime > 0f)
            {
                _colaTime -= dt;
                if (_colaTime <= 0f) _player.AbilitySpeedMultiplier = 1f;
            }

            if (InputAdapter.ColaPressed) UseCola();
            if (InputAdapter.TurretPressed) UseTurret();
            if (InputAdapter.HealPressed) UseHealStation();
        }

        private void UseCola()
        {
            ItemDefinition item = GameContent.GetItem(GameContent.ItemCola);
            if (!Unlocked(GameContent.ItemCola))
            {
                NotifyLocked(item);
                return;
            }
            if (_colaCooldown > 0f)
            {
                GameRoot.Instance.Notify("Кола ещё не готова: " + Mathf.CeilToInt(_colaCooldown) + " с.");
                return;
            }

            _colaTime = 20f;
            _colaCooldown = Mathf.Max(item.cooldown, 20f);
            _player.AbilitySpeedMultiplier = 1.3f;
            VFXManager.Instance?.PulseRing(_player.transform.position, 3f, new Color(1f, 0.55f, 0.15f), 0.7f);
            AudioManager.Instance?.PlaySfx("pickup", 0.65f, 1.2f);
            GameRoot.Instance.Notify("Кола: +30% скорости на 20 секунд.");
        }

        private void UseTurret()
        {
            ItemDefinition item = GameContent.GetItem(GameContent.ItemTurret);
            if (!Unlocked(GameContent.ItemTurret))
            {
                NotifyLocked(item);
                return;
            }
            _turrets.RemoveAll(t => t == null);
            if (_turretCooldown > 0f)
            {
                GameRoot.Instance.Notify("Турель перезаряжается: " + Mathf.CeilToInt(_turretCooldown) + " с.");
                return;
            }
            if (_turrets.Count >= 2)
            {
                GameRoot.Instance.Notify("Максимум две турели одновременно.");
                return;
            }

            Vector3 position = GroundAhead(2.4f);
            Turret turret = Turret.Create(position, 1);
            turret.transform.SetParent(_root, true);
            _turrets.Add(turret);
            _turretCooldown = Mathf.Max(5f, item.cooldown);
            AudioManager.Instance?.PlaySfx("place", 0.75f, 0.95f);
            GameRoot.Instance.Notify("Турель установлена (" + _turrets.Count + "/2).");
        }

        private void UseHealStation()
        {
            ItemDefinition item = GameContent.GetItem(GameContent.ItemHealStation);
            if (!Unlocked(GameContent.ItemHealStation))
            {
                NotifyLocked(item);
                return;
            }
            _stations.RemoveAll(s => s == null);
            if (_healCooldown > 0f)
            {
                GameRoot.Instance.Notify("Хилл-станция перезаряжается: " + Mathf.CeilToInt(_healCooldown) + " с.");
                return;
            }
            if (_stations.Count >= 1)
            {
                GameRoot.Instance.Notify("Можно поставить только одну хилл-станцию.");
                return;
            }

            Vector3 position = GroundAhead(2.6f);
            HealStation station = HealStation.Create(position);
            station.transform.SetParent(_root, true);
            _stations.Add(station);
            _healCooldown = Mathf.Max(5f, item.cooldown);
            AudioManager.Instance?.PlaySfx("place", 0.75f, 0.8f);
            GameRoot.Instance.Notify("Хилл-станция установлена. +10 HP каждые 5 с.");
        }

        private bool Unlocked(int itemId)
        {
            return GameRoot.Instance != null && GameRoot.Instance.Save != null &&
                   GameRoot.Instance.Save.IsItemUnlocked(itemId);
        }

        private void NotifyLocked(ItemDefinition item)
        {
            GameRoot.Instance?.Notify("«" + item.name + "» не куплен. Откройте арсенал (ESC).");
        }

        private Vector3 GroundAhead(float distance)
        {
            Vector3 basePosition = _player.transform.position + _player.transform.forward * distance;
            float y = basePosition.y;
            if (GameRoot.Instance != null && GameRoot.Instance.World != null)
            {
                y = GameRoot.Instance.World.SampleHeight(basePosition.x, basePosition.z);
            }
            return new Vector3(basePosition.x, y + 0.02f, basePosition.z);
        }

        public void Cleanup()
        {
            if (_player != null) _player.AbilitySpeedMultiplier = 1f;
            _turrets.Clear();
            _stations.Clear();
            if (_root != null) Destroy(_root.gameObject);
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
