using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Player;
using VerityShooter.Utils;

namespace VerityShooter.Combat
{
    public class Bomb : MonoBehaviour
    {
        public float Radius = 4.5f;
        public float Damage = 15f;
        private Rigidbody _rb;
        private bool _exploded;
        private float _fuse = 5f;

        public static Bomb Launch(Vector3 position, Vector3 velocity, float radius = 4.5f, float damage = 15f)
        {
            GameObject go = new GameObject("Verity Bomb");
            go.transform.position = position;
            Bomb bomb = go.AddComponent<Bomb>();
            bomb.Build(radius, damage);
            bomb._rb.linearVelocity = velocity;
            return bomb;
        }

        private void Build(float radius, float damage)
        {
            Radius = radius;
            Damage = damage;
            SphereCollider collider = gameObject.AddComponent<SphereCollider>();
            collider.radius = 0.28f;
            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 1.2f;
            _rb.useGravity = true;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "BombVisual";
            ball.transform.SetParent(transform, false);
            ball.transform.localScale = Vector3.one * 0.55f;
            Destroy(ball.GetComponent<Collider>());
            MeshRenderer mr = ball.GetComponent<MeshRenderer>();
            Material mat = MaterialFactory.Lit("bomb", new Color(0.08f, 0.09f, 0.1f), 0.7f, 0.5f);
            mr.sharedMaterial = mat;
            MaterialFactory.SetEmission(mat, new Color(1f, 0.25f, 0.1f), 0.6f);

            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Glow";
            glow.transform.SetParent(transform, false);
            glow.transform.localScale = Vector3.one * 0.36f;
            Destroy(glow.GetComponent<Collider>());
            glow.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Unlit("bombglow", new Color(1f, 0.32f, 0.1f));
        }

        private void Update()
        {
            _fuse -= Time.deltaTime;
            if (_fuse <= 0f) ExplodeNow();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_exploded) return;
            // Bombs explode when they hit the ground, like the original flying boss bombs.
            if (collision.contactCount > 0)
            {
                Vector3 n = collision.GetContact(0).normal;
                if (n.y > 0.3f) ExplodeNow();
            }
        }

        public void ExplodeNow()
        {
            if (_exploded) return;
            _exploded = true;
            Vector3 pos = transform.position;
            VFXManager.Instance?.Explosion(pos, Radius, new Color(1f, 0.5f, 0.12f));
            AudioManager.Instance?.Play3D("explosion", pos, 1.1f, Random.Range(0.9f, 1.05f));

            if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsAlive)
            {
                Vector3 d = PlayerHealth.Instance.transform.position - pos;
                float dist = d.magnitude;
                if (dist <= Radius)
                {
                    float damage = Damage * Mathf.Clamp01(1f - dist / Radius * 0.65f);
                    PlayerHealth.Instance.TakeDamage(new DamageInfo(damage, pos, d.normalized, gameObject, false, true));
                    CameraShake shake = Camera.main != null ? Camera.main.GetComponent<CameraShake>() : null;
                    if (shake != null) shake.Shake(0.55f, 0.35f);
                }
            }

            Destroy(gameObject);
        }
    }
}
