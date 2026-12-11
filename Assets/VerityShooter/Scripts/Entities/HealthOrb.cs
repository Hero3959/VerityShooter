using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Player;
using VerityShooter.Utils;

namespace VerityShooter.Entities
{
    /// <summary>Small green pickup dropped by defeated Verities. Restores health on touch.</summary>
    public class HealthOrb : MonoBehaviour
    {
        private const float HealAmount = 18f;
        private float _life = 35f;
        private float _time;
        private Vector3 _basePosition;
        private bool _collected;

        public static void Spawn(Vector3 position)
        {
            GameObject go = new GameObject("Health Orb");
            go.transform.position = position;
            HealthOrb orb = go.AddComponent<HealthOrb>();
            orb.Build();
        }

        private void Build()
        {
            _basePosition = transform.position;

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Orb";
            ball.transform.SetParent(transform, false);
            ball.transform.localScale = Vector3.one * 0.32f;
            Destroy(ball.GetComponent<Collider>());
            Material material = MaterialFactory.Lit("health_orb", new Color(0.35f, 0.95f, 0.45f), 0.5f);
            MaterialFactory.SetEmission(material, new Color(0.3f, 1f, 0.4f), 1.4f);
            ball.GetComponent<MeshRenderer>().sharedMaterial = material;

            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = Vector3.one * 0.55f;
            MeshFilter filter = ring.AddComponent<MeshFilter>();
            filter.sharedMesh = MeshFactory.CreateRing(0.7f, 1f, 24);
            MeshRenderer renderer = ring.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.UniqueTransparent(new Color(0.35f, 1f, 0.5f, 0.4f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            SphereCollider trigger = gameObject.AddComponent<SphereCollider>();
            trigger.radius = 0.7f;
            trigger.isTrigger = true;
            Rigidbody body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            transform.position = _basePosition + Vector3.up * (Mathf.Sin(_time * 2.4f) * 0.12f);
            transform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || !health.IsAlive) return;
            _collected = true;
            health.Heal(HealAmount);
            VFXManager.Instance?.HealPulse(transform.position);
            AudioManager.Instance?.Play3D("pickup", transform.position, 0.7f, 1.1f);
            Destroy(gameObject);
        }
    }
}
