using UnityEngine;

namespace VerityShooter.Utils
{
    public class CameraShake : MonoBehaviour
    {
        private float _trauma;
        private float _decay = 1.8f;
        private float _seed;

        private void Awake()
        {
            _seed = Random.value * 100f;
        }

        public void Shake(float amount, float duration = 0.25f)
        {
            _trauma = Mathf.Clamp01(Mathf.Max(_trauma, amount));
            _decay = 1f / Mathf.Max(0.05f, duration);
        }

        private void LateUpdate()
        {
            if (_trauma <= 0.0001f) return;
            _trauma = Mathf.Max(0f, _trauma - _decay * Time.unscaledDeltaTime);
            float t = Time.unscaledTime * 24f;
            float a = _trauma * _trauma;
            float x = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * 1.8f * a;
            float y = (Mathf.PerlinNoise(_seed + 10f, t) - 0.5f) * 2f * 1.8f * a;
            float z = (Mathf.PerlinNoise(_seed + 20f, t) - 0.5f) * 2f * 1.4f * a;
            transform.localRotation *= Quaternion.Euler(x, y, z);
        }
    }
}
