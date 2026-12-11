using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Entities;
using VerityShooter.Utils;

namespace VerityShooter.Combat
{
    public class Turret : MonoBehaviour
    {
        public int Level { get; private set; } = 1;
        public float Range { get; private set; } = 22f;

        private Transform _head;
        private Transform _muzzle;
        private float _cooldown;
        private float _shotFlash;
        private VerityEntity _target;

        public static Turret Create(Vector3 position, int level)
        {
            GameObject go = new GameObject("Verity Turret");
            go.transform.position = position;
            Turret turret = go.AddComponent<Turret>();
            turret.Build(level);
            return turret;
        }

        private void Build(int level)
        {
            Level = level;
            Material metal = MaterialFactory.Lit("turret_metal", new Color(0.24f, 0.28f, 0.3f), 0.65f, 0.4f);
            Material accent = MaterialFactory.Lit("turret_accent", new Color(0.95f, 0.75f, 0.18f), 0.3f, 0.2f);

            GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "Base";
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localScale = new Vector3(0.9f, 0.12f, 0.9f);
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = metal;
            Destroy(baseGo.GetComponent<Collider>());

            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Stem";
            stem.transform.SetParent(transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            stem.transform.localScale = new Vector3(0.23f, 0.35f, 0.23f);
            stem.GetComponent<MeshRenderer>().sharedMaterial = metal;
            Destroy(stem.GetComponent<Collider>());

            GameObject head = new GameObject("Head");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 0.82f, 0f);
            _head = head.transform;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(_head, false);
            body.transform.localScale = new Vector3(0.62f, 0.5f, 0.62f);
            body.GetComponent<MeshRenderer>().sharedMaterial = accent;
            Destroy(body.GetComponent<Collider>());

            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "Barrel";
            barrel.transform.SetParent(_head, false);
            barrel.transform.localPosition = new Vector3(0f, 0f, 0.55f);
            barrel.transform.localScale = new Vector3(0.12f, 0.12f, 0.8f);
            barrel.GetComponent<MeshRenderer>().sharedMaterial = metal;
            Destroy(barrel.GetComponent<Collider>());

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(_head, false);
            muzzle.transform.localPosition = new Vector3(0f, 0f, 1.0f);
            _muzzle = muzzle.transform;
        }

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            _shotFlash -= Time.deltaTime;
            _target = CombatRegistry.FindNearest(transform.position, Range);
            if (_target == null || !_target.IsAlive)
            {
                if (_head != null) _head.Rotate(Vector3.up, 22f * Time.deltaTime, Space.Self);
                return;
            }

            Vector3 d = _target.transform.position - _head.position;
            Quaternion look = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z), Vector3.up);
            _head.rotation = Quaternion.Slerp(_head.rotation, look, Time.deltaTime * 9f);
            if (_cooldown <= 0f)
            {
                _cooldown = 0.5f / (1f + 0.05f * Level);
                Fire(_target);
            }
        }

        private void Fire(VerityEntity target)
        {
            float damage = 10f + 5f * Level;
            Vector3 from = _muzzle != null ? _muzzle.position : transform.position + Vector3.up;
            Vector3 to = target.transform.position + Vector3.up * 0.2f;
            target.TakeDamage(new DamageInfo(damage, to, (to - from).normalized, gameObject, true));
            VFXManager.Instance?.Tracer(from, to, new Color(1f, 0.86f, 0.3f));
            VFXManager.Instance?.MuzzleFlash(from, (to - from).normalized);
            AudioManager.Instance?.Play3D("shot0", from, 0.35f, Random.Range(1.2f, 1.35f));
        }
    }
}
