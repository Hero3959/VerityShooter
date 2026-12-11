using UnityEngine;
using VerityShooter.Utils;

namespace VerityShooter.Combat
{
    public class SlowZone : MonoBehaviour
    {
        public float Radius { get; private set; } = 6f;
        public float Multiplier { get; private set; } = 0.45f;
        public float Duration { get; private set; } = 10f;

        private float _life;
        private float _pulse;
        private Material _material;
        private Vector3 _baseScale;

        public static SlowZone Create(Vector3 position, float radius, float duration)
        {
            GameObject go = new GameObject("Slow Zone");
            go.transform.position = new Vector3(position.x, position.y + 0.06f, position.z);
            SlowZone zone = go.AddComponent<SlowZone>();
            zone.Build(radius, duration);
            return zone;
        }

        private void Build(float radius, float duration)
        {
            Radius = radius;
            Duration = duration;
            _life = duration;
            GameObject disc = new GameObject("Disc");
            disc.transform.SetParent(transform, false);
            MeshFilter mf = disc.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshFactory.CreateRing(0.05f, 1f, 48);
            MeshRenderer mr = disc.AddComponent<MeshRenderer>();
            _material = MaterialFactory.UniqueTransparent(new Color(0.25f, 0.6f, 1f, 0.18f));
            mr.sharedMaterial = _material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            disc.transform.localScale = new Vector3(radius, 1f, radius);
            _baseScale = disc.transform.localScale;
            CombatRegistry.RegisterSlowZone(this);
        }

        public bool Contains(Vector3 position)
        {
            Vector3 d = position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= Radius * Radius;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            _pulse += Time.deltaTime;
            float alpha = Mathf.Clamp01(_life / Mathf.Max(0.1f, Duration));
            if (_material != null)
            {
                Color c = new Color(0.25f, 0.6f, 1f, 0.26f * alpha);
                _material.SetColor("_Color", c);
                if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", c);
            }
            float s = Radius * (0.96f + Mathf.Sin(_pulse * 2.2f) * 0.035f);
            transform.GetChild(0).localScale = new Vector3(s, 1f, s);
            if (_life <= 0f)
            {
                CombatRegistry.UnregisterSlowZone(this);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            CombatRegistry.UnregisterSlowZone(this);
        }
    }
}
