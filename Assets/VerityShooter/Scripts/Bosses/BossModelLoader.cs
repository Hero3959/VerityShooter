using UnityEngine;

namespace VerityShooter.Bosses
{
    /// <summary>
    /// Original behaviour: the in-engine Lord Verity placeholder is used.
    /// The real Sketchfab FBX is kept in Resources but is not loaded at runtime
    /// because runtime SkinnedMeshRenderer loading renders it invisible.
    /// </summary>
    public static class BossModelLoader
    {
        public static GameObject TryInstantiate(Transform parent, out bool usedRealModel)
        {
            usedRealModel = false;
            return null;
        }
    }
}