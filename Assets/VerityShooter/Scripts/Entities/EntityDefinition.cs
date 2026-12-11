using UnityEngine;

namespace VerityShooter.Entities
{
    public enum EntityKind
    {
        Yellow = 0,
        Red = 1,
        Green = 2,
        Blue = 3,
        Purple = 4,
        Orange = 5,
        Heavy = 6
    }

    [CreateAssetMenu(menuName = "Verity Shooter/Entity", fileName = "EntityDefinition")]
    public class EntityDefinition : ScriptableObject
    {
        public string displayName = "Verity";
        public EntityKind kind;
        public Color color = Color.yellow;
        public float maxHealth = 40f;
        public float radius = 0.55f;
        public float moveSpeed = 3.2f;
        public float jumpVelocity = 6.5f;
        public float jumpInterval = 0.9f;
        public float aggroRange = 42f;
        public float attackRange = 1.3f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.2f;
        public int score = 100;
        public bool mini;
        public bool noReward;
        public bool elite;

        public bool splitsOnDeath;
        public int splitCount = 3;

        public bool leavesSlowZone;
        public float slowZoneRadius = 6f;
        public float slowZoneDuration = 10f;

        public bool canTeleport;
        public float teleportInterval = 6f;

        public bool canSummon;
        public float summonInterval = 7f;
        public int summonCount = 2;

        public bool buffsAllies;
        public float buffInterval = 8f;
        public float buffDuration = 5f;
        public float buffMultiplier = 1.2f;
    }
}
