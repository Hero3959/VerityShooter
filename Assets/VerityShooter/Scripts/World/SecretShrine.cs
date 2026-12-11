using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Core;
using VerityShooter.Player;
using VerityShooter.Utils;

namespace VerityShooter.World
{
    /// <summary>Hidden shrine in the south-eastern grove. First interaction grants a reward.</summary>
    public class SecretShrine : MonoBehaviour, IInteractable
    {
        private Transform _orb;
        private GameObject _orbObject;
        private Light _light;
        private float _time;
        private bool _collected;

        public string Prompt
        {
            get
            {
                GameRoot game = GameRoot.Instance;
                if (game != null && game.Session != null && game.Session.SecretFound)
                    return "Тайник уже открыт";
                return "ОТКРЫТЬ ТАЙНИК ВЕРХОВНОГО САДА";
            }
        }

        public bool CanInteract => true;

        public static SecretShrine Create(Vector3 position, Transform parent)
        {
            GameObject go = new GameObject("Secret Shrine");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            SecretShrine shrine = go.AddComponent<SecretShrine>();
            shrine.Build();
            return shrine;
        }

        private void Build()
        {
            GameObject triggerGo = new GameObject("Trigger");
            triggerGo.transform.SetParent(transform, false);
            triggerGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            BoxCollider trigger = triggerGo.AddComponent<BoxCollider>();
            trigger.size = new Vector3(4f, 3.5f, 4f);
            trigger.isTrigger = true;

            Material stone = MaterialFactory.Lit("shrine_stone", new Color(0.68f, 0.7f, 0.62f), 0.2f);
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            pedestal.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
            Destroy(pedestal.GetComponent<Collider>());
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = stone;

            GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "Top";
            top.transform.SetParent(transform, false);
            top.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            top.transform.localScale = new Vector3(1.4f, 0.12f, 1.4f);
            Destroy(top.GetComponent<Collider>());
            top.GetComponent<MeshRenderer>().sharedMaterial = stone;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(transform, false);
            orb.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            orb.transform.localScale = Vector3.one * 0.5f;
            Destroy(orb.GetComponent<Collider>());
            Material orbMat = MaterialFactory.Lit("shrine_orb", new Color(0.4f, 0.95f, 0.65f), 0.8f);
            MaterialFactory.SetEmission(orbMat, new Color(0.3f, 1f, 0.55f), 1.8f);
            orb.GetComponent<MeshRenderer>().sharedMaterial = orbMat;
            _orb = orb.transform;
            _orbObject = orb;

            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            ring.transform.localScale = new Vector3(1.8f, 1f, 1.8f);
            MeshFilter ringFilter = ring.AddComponent<MeshFilter>();
            ringFilter.sharedMesh = MeshFactory.CreateRing(0.62f, 1f, 40);
            MeshRenderer ringRenderer = ring.AddComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = MaterialFactory.UniqueTransparent(new Color(0.4f, 1f, 0.6f, 0.3f));
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Light light = new GameObject("Shrine Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.35f, 1f, 0.6f);
            light.range = 10f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
            _light = light;
        }

        /// <summary>Restores the shrine at the start of a new run.</summary>
        public void ResetForRun()
        {
            _collected = false;
            if (_orbObject != null) _orbObject.SetActive(true);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_orb != null)
            {
                _orb.Rotate(Vector3.up, 45f * Time.deltaTime, Space.World);
                _orb.localPosition = new Vector3(0f, 1.6f + Mathf.Sin(_time * 1.9f) * 0.12f, 0f);
            }
            if (_light != null) _light.intensity = 1.4f + Mathf.Sin(_time * 2.4f) * 0.35f;
        }

        public void Interact(PlayerController player)
        {
            GameRoot game = GameRoot.Instance;
            if (game == null) return;
            if (_collected || game.Session.SecretFound)
            {
                game.Notify("Тайник уже открыт.");
                return;
            }

            _collected = true;
            game.Session.FindSecret();
            if (game.Player != null && game.Player.Health != null) game.Player.Health.Heal(50f);
            VFXManager.Instance?.PulseRing(transform.position, 8f, new Color(0.4f, 1f, 0.6f), 1.2f);
            VFXManager.Instance?.HealPulse(transform.position + Vector3.up * 1.5f);
            AudioManager.Instance?.PlaySfx("victory", 0.55f, 1.3f);
            if (_orb != null) _orb.gameObject.SetActive(false);
            game.Notify("Тайник найден: +500 очков и +50 HP!", 4f);
        }
    }
}
