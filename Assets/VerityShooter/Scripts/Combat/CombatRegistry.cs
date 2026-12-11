using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Entities;

namespace VerityShooter.Combat
{
    /// <summary>
    /// Lightweight registry used by turrets, spawners and ability code. It avoids
    /// expensive scene-wide FindObjectOfType calls during combat.
    /// </summary>
    public static class CombatRegistry
    {
        private static readonly List<VerityEntity> Entities = new List<VerityEntity>();
        private static readonly List<SlowZone> SlowZones = new List<SlowZone>();

        public static IReadOnlyList<VerityEntity> AliveEntities => Entities;
        public static IReadOnlyList<SlowZone> ActiveSlowZones => SlowZones;
        public static object Boss { get; set; }

        public static void Register(VerityEntity entity)
        {
            if (entity != null && !Entities.Contains(entity)) Entities.Add(entity);
        }

        public static void Unregister(VerityEntity entity)
        {
            if (entity != null) Entities.Remove(entity);
        }

        public static void Clear()
        {
            Entities.Clear();
            SlowZones.Clear();
            Boss = null;
        }

        public static VerityEntity FindNearest(Vector3 position, float range)
        {
            VerityEntity best = null;
            float bestSqr = range * range;
            for (int i = 0; i < Entities.Count; i++)
            {
                VerityEntity e = Entities[i];
                if (e == null || !e.IsAlive) continue;
                float d = (e.transform.position - position).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = e;
                }
            }
            return best;
        }

        public static void RegisterSlowZone(SlowZone zone)
        {
            if (zone != null && !SlowZones.Contains(zone)) SlowZones.Add(zone);
        }

        public static void UnregisterSlowZone(SlowZone zone)
        {
            if (zone != null) SlowZones.Remove(zone);
        }

        public static float SlowMultiplier(Vector3 position)
        {
            for (int i = SlowZones.Count - 1; i >= 0; i--)
            {
                SlowZone z = SlowZones[i];
                if (z == null) { SlowZones.RemoveAt(i); continue; }
                if (z.Contains(position)) return z.Multiplier;
            }
            return 1f;
        }

        public static void DamageRadius(Vector3 center, float radius, float damage, bool fromPlayer, GameObject source, float falloff = 1f)
        {
            for (int i = Entities.Count - 1; i >= 0; i--)
            {
                VerityEntity e = Entities[i];
                if (e == null || !e.IsAlive) continue;
                Vector3 delta = e.transform.position - center;
                float d = delta.magnitude;
                if (d > radius) continue;
                float t = falloff > 0f ? Mathf.Clamp01(1f - d / radius * falloff) : 1f;
                e.TakeDamage(new DamageInfo(damage * t, e.transform.position, delta.normalized, source, fromPlayer, true));
            }
        }
    }
}
