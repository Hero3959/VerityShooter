using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VerityShooter.Utils
{
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }
        public static event Action HitConfirmed;

        private readonly List<TracerFx> _tracers = new List<TracerFx>();
        private int _tracerCursor;
        private ParticleSystem _sparks;
        private ParticleSystem _dust;
        private ParticleSystem _death;
        private ParticleSystem _heal;
        private ParticleSystem _muzzle;

        public static VFXManager Create(Transform parent)
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("VFX");
            go.transform.SetParent(parent, false);
            return go.AddComponent<VFXManager>();
        }

        private void Awake()
        {
            Instance = this;
            _sparks = CreateSystem("Sparks", new Color(1f, 0.72f, 0.18f), 0.06f, 0.32f, 0.7f);
            _dust = CreateSystem("Dust", new Color(0.62f, 0.55f, 0.42f, 0.7f), 0.11f, 0.55f, 0.15f);
            _death = CreateSystem("Death", new Color(1f, 0.84f, 0.16f), 0.13f, 0.75f, 0.5f);
            _heal = CreateSystem("Heal", new Color(0.35f, 0.95f, 0.55f), 0.1f, 0.8f, 0.05f);
            _muzzle = CreateSystem("Muzzle", new Color(1f, 0.74f, 0.25f), 0.045f, 0.12f, 0.2f);

            for (int i = 0; i < 28; i++)
            {
                GameObject lineGo = new GameObject("Tracer_" + i);
                lineGo.transform.SetParent(transform, false);
                LineRenderer line = lineGo.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startWidth = 0.022f;
                line.endWidth = 0.022f;
                line.numCapVertices = 2;
                line.material = MaterialFactory.UniqueTransparent(Color.white);
                line.startColor = new Color(1f, 0.85f, 0.4f, 0.8f);
                line.endColor = new Color(1f, 0.55f, 0.1f, 0f);
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                TracerFx fx = lineGo.AddComponent<TracerFx>();
                fx.Setup(line);
                lineGo.SetActive(false);
                _tracers.Add(fx);
            }
        }

        private ParticleSystem CreateSystem(string name, Color color, float size, float life, float gravity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 512;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.material = MaterialFactory.UniqueTransparent(Color.white);
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sortMode = ParticleSystemSortMode.Distance;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ConfirmHit()
        {
            HitConfirmed?.Invoke();
        }

        public void Tracer(Vector3 from, Vector3 to, Color color)
        {
            if (_tracers.Count == 0) return;
            TracerFx fx = _tracers[_tracerCursor++ % _tracers.Count];
            fx.Play(from, to, color);
        }

        public void Impact(Vector3 point, Vector3 normal, Color? color = null)
        {
            if (_sparks == null) return;
            Color c = color ?? new Color(1f, 0.72f, 0.18f);
            for (int i = 0; i < 7; i++)
            {
                Vector3 dir = (normal + UnityEngine.Random.insideUnitSphere * 1.2f).normalized;
                Emit(_sparks, point + normal * 0.03f, dir * UnityEngine.Random.Range(1.5f, 4.5f), c, UnityEngine.Random.Range(0.035f, 0.07f), UnityEngine.Random.Range(0.18f, 0.4f));
            }
            for (int i = 0; i < 3; i++)
            {
                Emit(_dust, point, UnityEngine.Random.insideUnitSphere * 0.6f + Vector3.up * 0.4f, new Color(0.62f, 0.55f, 0.42f, 0.55f), UnityEngine.Random.Range(0.18f, 0.34f), 0.7f);
            }
        }

        public void DeathBurst(Vector3 point, Color color)
        {
            if (_death == null) return;
            for (int i = 0; i < 18; i++)
            {
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                Emit(_death, point, dir * UnityEngine.Random.Range(2f, 7f) + Vector3.up * 2f, color, UnityEngine.Random.Range(0.08f, 0.18f), UnityEngine.Random.Range(0.45f, 0.95f));
            }
            for (int i = 0; i < 6; i++)
            {
                Emit(_dust, point, UnityEngine.Random.insideUnitSphere * 1.2f + Vector3.up * 0.6f, new Color(0.7f, 0.62f, 0.48f, 0.6f), UnityEngine.Random.Range(0.25f, 0.5f), 1.1f);
            }
        }

        public void MuzzleFlash(Vector3 point, Vector3 forward)
        {
            if (_muzzle == null) return;
            for (int i = 0; i < 3; i++)
            {
                Emit(_muzzle, point, forward * UnityEngine.Random.Range(2f, 5f) + UnityEngine.Random.insideUnitSphere, new Color(1f, 0.7f, 0.2f), UnityEngine.Random.Range(0.05f, 0.1f), 0.08f);
            }
        }

        public void HealPulse(Vector3 point)
        {
            if (_heal == null) return;
            for (int i = 0; i < 10; i++)
            {
                Emit(_heal, point + UnityEngine.Random.insideUnitSphere * 0.6f, Vector3.up * UnityEngine.Random.Range(0.8f, 2.2f), new Color(0.35f, 0.95f, 0.55f), UnityEngine.Random.Range(0.06f, 0.12f), 1.2f);
            }
        }

        public void Explosion(Vector3 point, float radius, Color color)
        {
            Impact(point, Vector3.up, color);
            DeathBurst(point, color);
            PulseRing(point, radius, color, 0.35f);
        }

        public void PulseRing(Vector3 point, float radius, Color color, float duration)
        {
            GameObject go = new GameObject("PulseRing");
            go.transform.position = point + Vector3.up * 0.12f;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshFactory.CreateRing(0.9f, 1f, 48);
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = MaterialFactory.UniqueTransparent(color);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            PulseRing fx = go.AddComponent<PulseRing>();
            fx.Setup(radius, duration, color);
        }

        private void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, Color color, float size, float life)
        {
            if (ps == null) return;
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = life
            };
            ps.Emit(ep, 1);
        }
    }

    public class TracerFx : MonoBehaviour
    {
        private LineRenderer _line;
        private float _life;
        private float _time;
        private Color _color;

        public void Setup(LineRenderer line)
        {
            _line = line;
        }

        public void Play(Vector3 from, Vector3 to, Color color)
        {
            gameObject.SetActive(true);
            enabled = true;
            _line.SetPosition(0, from);
            _line.SetPosition(1, to);
            _line.startColor = new Color(color.r, color.g, color.b, 0.9f);
            _line.endColor = new Color(color.r, color.g, color.b, 0f);
            _color = color;
            _life = 0.085f;
            _time = 0f;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(_time / _life);
            _line.startColor = new Color(_color.r, _color.g, _color.b, a * 0.9f);
            _line.endColor = new Color(_color.r, _color.g, _color.b, 0f);
            if (_time >= _life)
            {
                gameObject.SetActive(false);
                enabled = false;
            }
        }
    }

    public class PulseRing : MonoBehaviour
    {
        private float _radius;
        private float _duration;
        private float _time;
        private Color _color;
        private MeshRenderer _renderer;
        private Material _material;

        public void Setup(float radius, float duration, Color color)
        {
            _radius = Mathf.Max(0.1f, radius);
            _duration = Mathf.Max(0.05f, duration);
            _color = color;
            _renderer = GetComponent<MeshRenderer>();
            _material = _renderer.material;
            transform.localScale = Vector3.one * 0.1f;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            float t = Mathf.Clamp01(_time / _duration);
            float s = Mathf.Lerp(0.1f, _radius, 1f - (1f - t) * (1f - t));
            transform.localScale = new Vector3(s, 1f, s);
            Color c = _color;
            c.a *= 1f - t;
            if (_material != null) _material.SetColor("_Color", c);
            if (_material != null && _material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", c);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
