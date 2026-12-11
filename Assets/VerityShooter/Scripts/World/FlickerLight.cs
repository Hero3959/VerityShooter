using UnityEngine;

namespace VerityShooter.World
{
    public class FlickerLight : MonoBehaviour
    {
        public float BaseIntensity = 1.6f;
        public float Amount = 0.35f;
        public float Speed = 7f;

        private Light _light;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
            if (_light != null) BaseIntensity = _light.intensity;
        }

        private void Update()
        {
            if (_light == null) return;
            float noise = Mathf.PerlinNoise(_seed + Time.time * Speed * 0.1f, _seed + 0.37f);
            _light.intensity = BaseIntensity + (noise - 0.5f) * 2f * Amount;
        }
    }
}
