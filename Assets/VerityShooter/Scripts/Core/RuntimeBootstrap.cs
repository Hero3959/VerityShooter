using UnityEngine;

namespace VerityShooter.Core
{
    public static class RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGameRoot()
        {
            if (Object.FindFirstObjectByType<GameRoot>() != null) return;
            GameObject go = new GameObject("Verity Shooter");
            go.AddComponent<GameRoot>();
        }
    }
}
