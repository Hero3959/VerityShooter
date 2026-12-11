using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Player;
using VerityShooter.Utils;

namespace VerityShooter.Combat
{
    public class HealStation : MonoBehaviour
    {
        public float Radius = 8f;
        public float HealAmount = 10f;

        private float _timer = 0.5f;
        private float _pulse;
        private Transform _crystal;

        public static HealStation Create(Vector3 position)
        {
            GameObject go = new GameObject("Heal Station");
            go.transform.position = position;
            HealStation station = go.AddComponent<HealStation>();
            station.Build();
            return station;
        }

        private void Build()
        {
            Material stone = MaterialFactory.Lit("heal_stone", new Color(0.62f, 0.64f, 0.58f), 0.15f);
            Material green = MaterialFactory.Lit("heal_green", new Color(0.25f, 0.9f, 0.45f), 0.4f);
            MaterialFactory.SetEmission(green, new Color(0.2f, 0.9f, 0.35f), 1.2f);

            GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "Base";
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localScale = new Vector3(0.85f, 0.1f, 0.85f);
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = stone;
            Destroy(baseGo.GetComponent<Collider>());

            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "Crystal";
            crystal.transform.SetParent(transform, false);
            crystal.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            crystal.transform.localScale = Vector3.one * 0.45f;
            crystal.GetComponent<MeshRenderer>().sharedMaterial = green;
            Destroy(crystal.GetComponent<Collider>());
            _crystal = crystal.transform;

            Light light = new GameObject("Heal Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.35f, 1f, 0.5f);
            light.range = 5f;
            light.intensity = 1.3f;
            light.shadows = LightShadows.None;
        }

        private void Update()
        {
            _pulse += Time.deltaTime;
            if (_crystal != null)
            {
                _crystal.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
                _crystal.localPosition = new Vector3(0f, 0.6f + Mathf.Sin(_pulse * 2f) * 0.08f, 0f);
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 5f;
            VFXManager.Instance?.HealPulse(transform.position + Vector3.up * 0.4f);
            VFXManager.Instance?.PulseRing(transform.position, Radius, new Color(0.3f, 1f, 0.5f, 0.5f), 1.2f);
            AudioManager.Instance?.Play3D("heal", transform.position, 0.6f);
            if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsAlive)
            {
                Vector3 d = PlayerHealth.Instance.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= Radius * Radius) PlayerHealth.Instance.Heal(HealAmount);
            }
        }
    }
}
