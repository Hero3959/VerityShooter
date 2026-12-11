using UnityEngine;

namespace VerityShooter.Combat
{
    [CreateAssetMenu(menuName = "Verity Shooter/Weapon", fileName = "Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        public string displayName = "Оружие";
        public string shortName = "ОРУЖИЕ";
        public int slot;
        public int price;
        public string category = "Пистолеты";
        public string description = "Обычное огнестрельное оружие.";
        public float fireInterval = 0.15f;
        public float baseDamage = 18f;
        public float damagePerLevel = 0.08f;
        public float spread = 0.005f;
        public float recoilPitch = 0.5f;
        public float recoilYaw = 0.2f;
        public float reloadTime = 1.5f;
        public float range = 200f;
        public int magazine = 20;
        public int pellets = 1;
        public bool automatic = true;
        public Color bodyColor = new Color(0.25f, 0.27f, 0.3f);
        public float viewmodelScale = 1f;
        public float viewmodelKick = 0.08f;
        public int soundIndex;
        public int baseUpgradeCost = 60;
        public float upgradeCostGrowth = 1.55f;
        public int maxLevel = 10;

        public float DamageAtLevel(int level)
        {
            int lvl = Mathf.Max(1, level);
            return baseDamage * (1f + damagePerLevel * (lvl - 1));
        }

        public int MagazineAtLevel(int level)
        {
            int lvl = Mathf.Max(1, level);
            int bonus = Mathf.Max(0, lvl - 1) * 2;
            return Mathf.Max(1, magazine + bonus);
        }

        public int UpgradeCost(int level)
        {
            int lvl = Mathf.Max(1, level);
            float growth = upgradeCostGrowth > 1f ? upgradeCostGrowth : 1.55f;
            int cost = Mathf.RoundToInt(baseUpgradeCost * Mathf.Pow(growth, lvl - 1));
            return Mathf.Max(10, cost);
        }
    }
}
