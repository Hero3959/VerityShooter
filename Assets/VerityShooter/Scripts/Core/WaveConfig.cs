using UnityEngine;

namespace VerityShooter.Core
{
    /// <summary>Scriptable wave configuration created at runtime like the other content objects.</summary>
    [CreateAssetMenu(menuName = "Verity Shooter/WaveConfig", fileName = "WaveConfig")]
    public class WaveConfig : ScriptableObject
    {
        public int firstWaveBaseCount = 6;
        public int countGrowthPerWave = 2;
        public int eliteEvery = 5;
        public int bossEvery = 10;
        public float intermissionSeconds = 6f;
    }
}
