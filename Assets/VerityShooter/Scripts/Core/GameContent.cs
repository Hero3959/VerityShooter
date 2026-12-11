using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Combat;
using VerityShooter.Entities;

namespace VerityShooter.Core
{
    public class ItemDefinition
    {
        public int id;
        public string name;
        public string shortName;
        public string description;
        public int price;
        public float cooldown;

        public ItemDefinition(int id, string name, string shortName, string description, int price, float cooldown)
        {
            this.id = id;
            this.name = name;
            this.shortName = shortName;
            this.description = description;
            this.price = price;
            this.cooldown = cooldown;
        }
    }

    /// <summary>
    /// Runtime content database. ScriptableObject assets can override these values;
    /// defaults are created in code so the game runs immediately after opening the project.
    /// </summary>
    public static class GameContent
    {
        public const int ItemCola = 0;
        public const int ItemTurret = 1;
        public const int ItemHealStation = 2;

        private static List<WeaponDefinition> _weapons;
        private static List<EntityDefinition> _entities;
        private static List<ItemDefinition> _items;
        private static WaveConfig _waves;

        public static IReadOnlyList<WeaponDefinition> Weapons
        {
            get
            {
                if (_weapons == null) BuildWeapons();
                return _weapons;
            }
        }

        public static WaveConfig Waves
        {
            get
            {
                if (_waves == null) _waves = CreateDefaultWaves();
                return _waves;
            }
        }

        public static IReadOnlyList<ItemDefinition> Items
        {
            get
            {
                if (_items == null) BuildItems();
                return _items;
            }
        }

        public static ItemDefinition GetItem(int id)
        {
            if (_items == null) BuildItems();
            for (int i = 0; i < _items.Count; i++) if (_items[i].id == id) return _items[i];
            return _items[0];
        }

        public static EntityDefinition GetEntity(EntityKind kind, bool mini = false)
        {
            if (_entities == null) BuildEntities();
            for (int i = 0; i < _entities.Count; i++)
            {
                if (_entities[i].kind == kind) return _entities[i];
            }
            return _entities[0];
        }

        private static WaveConfig CreateDefaultWaves()
        {
            WaveConfig config = ScriptableObject.CreateInstance<WaveConfig>();
            config.firstWaveBaseCount = 6;
            config.countGrowthPerWave = 2;
            config.eliteEvery = 5;
            config.bossEvery = 10;
            config.intermissionSeconds = 6f;
            return config;
        }

        private static void BuildWeapons()
        {
            _weapons = new List<WeaponDefinition>
            {
                Weapon("Пистолет", "ПИСТОЛЕТ", 0, 0, 0.16f, 18f, 0.002f, 1.1f, 0.15f, 1.0f, 200f, 12, 1, false, new Color(0.28f, 0.30f, 0.34f), 1f, 0.05f, 0),
                Weapon("Автомат", "АВТОМАТ", 1, 100, 0.075f, 12f, 0.008f, 0.42f, 0.28f, 1.5f, 180f, 30, 1, true, new Color(0.18f, 0.32f, 0.24f), 1.05f, 0.06f, 1),
                Weapon("Дробовик", "ДРОБОВИК", 2, 250, 0.62f, 9f, 0.052f, 2.5f, 1.1f, 2.2f, 70f, 6, 8, false, new Color(0.38f, 0.24f, 0.13f), 1.1f, 0.16f, 2),
                Weapon("Винтовка", "ВИНТОВКА", 3, 500, 0.13f, 26f, 0.004f, 0.85f, 0.35f, 1.8f, 260f, 20, 1, true, new Color(0.28f, 0.28f, 0.34f), 1.1f, 0.08f, 3),
                Weapon("Снайперка", "СНАЙПЕРКА", 4, 800, 0.75f, 110f, 0f, 3.8f, 0.5f, 2.5f, 450f, 5, 1, false, new Color(0.14f, 0.15f, 0.19f), 1.25f, 0.2f, 4),
                Weapon("Миниган", "МИНИГАН", 5, 1500, 0.045f, 8f, 0.03f, 0.3f, 0.4f, 4.0f, 150f, 100, 1, true, new Color(0.45f, 0.18f, 0.14f), 1.2f, 0.04f, 5),
                Weapon("Плазменная пушка", "ПЛАЗМА", 6, 2000, 0.45f, 45f, 0.003f, 1.5f, 0.3f, 2.5f, 300f, 8, 1, false, new Color(0.20f, 0.40f, 0.60f), 1.15f, 0.10f, 6),
                Weapon("Тяжёлый дробовик", "ДРОБОВИК+", 7, 2200, 1.2f, 12f, 0.08f, 2.0f, 1.0f, 3.0f, 60f, 4, 12, false, new Color(0.50f, 0.25f, 0.15f), 1.20f, 0.14f, 2),
                Weapon("Пулемёт", "ПУЛЁМЁТ", 8, 2500, 0.05f, 10f, 0.015f, 0.3f, 0.5f, 3.5f, 200f, 60, 1, true, new Color(0.30f, 0.30f, 0.30f), 1.00f, 0.06f, 7),
                Weapon("Энергетический пистолет", "ЭНЕРГОПИСТОЛЕТ", 9, 2800, 0.10f, 14f, 0.004f, 0.8f, 0.3f, 1.2f, 180f, 18, 1, true, new Color(0.80f, 0.40f, 0.10f), 0.95f, 0.05f, 0)
            };
        }

        private static WeaponDefinition Weapon(string name, string shortName, int slot, int price, float interval, float damage,
            float spread, float recoilPitch, float recoilYaw, float reload, float range, int magazine, int pellets,
            bool automatic, Color color, float scale, float kick, int sound)
        {
            WeaponDefinition w = ScriptableObject.CreateInstance<WeaponDefinition>();
            w.name = "Weapon_" + slot;
            w.displayName = name;
            w.shortName = shortName;
            w.slot = slot;
            w.price = price;
            w.fireInterval = interval;
            w.baseDamage = damage;
            w.spread = spread;
            w.recoilPitch = recoilPitch;
            w.recoilYaw = recoilYaw;
            w.reloadTime = reload;
            w.range = range;
            w.magazine = magazine;
            w.pellets = pellets;
            w.automatic = automatic;
            w.bodyColor = color;
            w.viewmodelScale = scale;
            w.viewmodelKick = kick;
            w.soundIndex = sound;
            return w;
        }

        private static void BuildItems()
        {
            _items = new List<ItemDefinition>
            {
                new ItemDefinition(ItemCola, "Кола", "КОЛА", "+30% скорости на 20 секунд. Перезарядка 20 секунд.", 200, 20f),
                new ItemDefinition(ItemTurret, "Гаечный ключ", "ТУРЕЛЬ", "Ставит автоматическую турель (максимум 2). Перезарядка 30 секунд.", 500, 30f),
                new ItemDefinition(ItemHealStation, "Хилл станция", "ХИЛЛ", "Волна лечения +10 HP каждые 5 секунд в радиусе 8 метров.", 350, 0f)
            };
        }

        private static void BuildEntities()
        {
            _entities = new List<EntityDefinition>();
            _entities.Add(Entity("yellow verity", EntityKind.Yellow, new Color(0.98f, 0.82f, 0.08f), 40f, 0.55f, 3.2f, 6.5f, 0.9f, 42f, 1.3f, 7f, 100));
            _entities.Add(Entity("red verity", EntityKind.Red, new Color(0.94f, 0.16f, 0.14f), 30f, 0.46f, 4.4f, 7.4f, 0.62f, 48f, 1.2f, 9f, 150));

            EntityDefinition green = Entity("green verity", EntityKind.Green, new Color(0.25f, 0.82f, 0.28f), 90f, 0.85f, 2.5f, 5.9f, 1.15f, 38f, 1.7f, 11f, 200);
            green.splitsOnDeath = true;
            green.splitCount = 3;
            _entities.Add(green);

            EntityDefinition blue = Entity("blue verity", EntityKind.Blue, new Color(0.22f, 0.59f, 1f), 55f, 0.6f, 3.0f, 6.2f, 0.95f, 42f, 1.35f, 8f, 250);
            blue.leavesSlowZone = true;
            blue.slowZoneRadius = 6f;
            blue.slowZoneDuration = 10f;
            _entities.Add(blue);

            EntityDefinition purple = Entity("purple verity", EntityKind.Purple, new Color(0.64f, 0.27f, 0.9f), 65f, 0.6f, 3.4f, 6.8f, 0.8f, 45f, 1.35f, 8f, 350);
            purple.canTeleport = true;
            purple.teleportInterval = 6f;
            purple.canSummon = true;
            purple.summonInterval = 7f;
            purple.summonCount = 2;
            _entities.Add(purple);

            EntityDefinition orange = Entity("orange verity", EntityKind.Orange, new Color(1f, 0.52f, 0.08f), 260f, 1.35f, 1.8f, 4.6f, 1.5f, 45f, 2.4f, 20f, 600);
            orange.buffsAllies = true;
            orange.buffInterval = 8f;
            orange.buffDuration = 5f;
            orange.buffMultiplier = 1.18f;
            _entities.Add(orange);
            _entities.Add(Entity("каменный верити", EntityKind.Heavy, new Color(0.58f, 0.55f, 0.5f), 420f, 1.05f, 2.0f, 4.2f, 2.2f, 40f, 1.3f, 22f, 400));
        }

        private static EntityDefinition Entity(string name, EntityKind kind, Color color, float hp, float radius, float speed,
            float jump, float interval, float aggro, float attackRange, float attackDamage, int score)
        {
            EntityDefinition e = ScriptableObject.CreateInstance<EntityDefinition>();
            e.name = "Entity_" + kind;
            e.displayName = name;
            e.kind = kind;
            e.color = color;
            e.maxHealth = hp;
            e.radius = radius;
            e.moveSpeed = speed;
            e.jumpVelocity = jump;
            e.jumpInterval = interval;
            e.aggroRange = aggro;
            e.attackRange = attackRange;
            e.attackDamage = attackDamage;
            e.attackCooldown = 1.25f;
            e.score = score;
            return e;
        }
    }
}
