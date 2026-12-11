using System;
using System.Collections.Generic;
using UnityEngine;

namespace VerityShooter.Audio
{
    /// <summary>
    /// Synthesises compact placeholder SFX so the game has sound even without a
    /// commercial audio library. The two original music tracks from the APK are used.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        public static AudioClip Get(string key)
        {
            if (Cache.TryGetValue(key, out AudioClip clip)) return clip;
            clip = Create(key);
            Cache[key] = clip;
            return clip;
        }

        public static void Preload()
        {
            string[] keys =
            {
                "jump", "land", "hit", "kill", "death", "explosion", "reload",
                "roar", "pickup", "heal", "place", "click", "wind", "birds",
                "shot0", "shot1", "shot2", "shot3", "shot4", "shot5", "shot6", "shot7",
                "boss_bomb", "shockwave", "switch", "hurt", "victory"
            };
            for (int i = 0; i < keys.Length; i++) Get(keys[i]);
        }

        private static AudioClip Create(string key)
        {
            switch (key)
            {
                case "jump": return Make(key, 0.14f, t => Chirp(t, 0.14f, 220f, 520f, 0.25f));
                case "land": return Make(key, 0.16f, t => Sine(t, 95f - t * 120f) * Env(t, 0.16f, 0.002f, 2.4f) * 0.55f + Noise(t) * 0.04f);
                case "hit": return Make(key, 0.08f, t => (Noise(t) * 0.5f + Sine(t, 1100f) * 0.5f) * Env(t, 0.08f, 0.001f, 4.5f));
                case "kill": return Make(key, 0.3f, t => (Sine(t, 300f - t * 500f) * 0.55f + Noise(t) * 0.22f) * Env(t, 0.3f, 0.005f, 2.2f));
                case "death": return Make(key, 0.45f, t => (Sine(t, 220f - t * 300f) * 0.5f + Noise(t) * 0.3f) * Env(t, 0.45f, 0.005f, 1.8f));
                case "explosion": return Make(key, 1.15f, ExplosionSample);
                case "reload": return Make(key, 0.9f, ReloadSample);
                case "roar": return Make(key, 1.8f, RoarSample);
                case "pickup": return Make(key, 0.45f, PickupSample);
                case "heal": return Make(key, 0.65f, HealSample);
                case "place": return Make(key, 0.28f, t => (Sine(t, 130f - t * 90f) * 0.5f + Noise(t) * 0.2f) * Env(t, 0.28f, 0.004f, 2.6f));
                case "click": return Make(key, 0.06f, t => Sine(t, 900f - t * 1200f) * Env(t, 0.06f, 0.001f, 7f) * 0.25f);
                case "wind": return MakeLoop(key, 8f, WindSample);
                case "birds": return Make(key, 2.4f, BirdsSample);
                case "shot0": return Make(key, 0.14f, ShotSample(0));
                case "shot1": return Make(key, 0.09f, ShotSample(1));
                case "shot2": return Make(key, 0.26f, ShotSample(2));
                case "shot3": return Make(key, 0.13f, ShotSample(3));
                case "shot4": return Make(key, 0.34f, ShotSample(4));
                case "shot6": return Make(key, 0.34f, ShotSample(6));
                case "shot7": return Make(key, 0.10f, ShotSample(7));
                case "boss_bomb": return Make(key, 0.55f, t => (Noise(t) * 0.4f + Sine(t, 70f - t * 30f) * 0.5f) * Env(t, 0.55f, 0.01f, 2.2f));
                case "shockwave": return Make(key, 0.8f, t => (Sine(t, 55f - t * 25f) * 0.6f + Noise(t) * 0.25f) * Env(t, 0.8f, 0.02f, 1.5f));
                case "switch": return Make(key, 0.12f, t => (Noise(t) * 0.3f + Sine(t, 420f) * 0.2f) * Env(t, 0.12f, 0.001f, 5f));
                case "hurt": return Make(key, 0.2f, t => (Sine(t, 180f - t * 200f) * 0.55f + Noise(t) * 0.15f) * Env(t, 0.2f, 0.002f, 3f));
                case "victory": return Make(key, 1.5f, VictorySample);
                default: return Make(key, 0.1f, t => Sine(t, 440f) * Env(t, 0.1f, 0.002f, 5f) * 0.3f);
            }
        }

        private static AudioClip Make(string name, float duration, Func<float, float> fn)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(fn(t), -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("Verity_" + name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeLoop(string name, float duration, Func<float, float> fn)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[samples];
            int fade = Mathf.Min(SampleRate / 2, samples / 4);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float v = fn(t);
                if (i < fade) v *= i / (float)fade;
                if (i > samples - fade) v *= (samples - i) / (float)fade;
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("Verity_" + name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Env(float t, float duration, float attack, float decay)
        {
            if (t < attack) return t / Mathf.Max(0.0001f, attack);
            float d = Mathf.Clamp01((t - attack) / Mathf.Max(0.0001f, duration - attack));
            return Mathf.Pow(1f - d, decay);
        }

        private static float Sine(float t, float frequency)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        private static float Chirp(float t, float duration, float f0, float f1, float amp)
        {
            float u = Mathf.Clamp01(t / duration);
            float f = Mathf.Lerp(f0, f1, u);
            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Sin(Mathf.PI * u) * amp;
        }

        private static float Noise(float t)
        {
            unchecked
            {
                int n = (int)(t * 44100f) * 1103515245 + 12345;
                n ^= n >> 13;
                return ((n & 0xFFFF) / 32768f) - 1f;
            }
        }

        private static float ExplosionSample(float t)
        {
            float n = Noise(t) * 0.55f;
            float low = Sine(t, 48f - t * 20f) * 0.5f;
            float crack = Noise(t * 1.7f) * 0.35f * Mathf.Exp(-t * 18f);
            return (n + low) * Mathf.Exp(-t * 3.2f) + crack;
        }

        private static float ReloadSample(float t)
        {
            float a = t > 0.05f && t < 0.09f ? Noise(t) * Mathf.Exp(-(t - 0.05f) * 90f) : 0f;
            float b = t > 0.48f && t < 0.54f ? Noise(t) * Mathf.Exp(-(t - 0.48f) * 70f) : 0f;
            float c = t > 0.74f && t < 0.81f ? Sine(t, 520f) * Mathf.Exp(-(t - 0.74f) * 40f) * 0.25f : 0f;
            return a + b + c;
        }

        private static float RoarSample(float t)
        {
            float baseFreq = 52f + Mathf.Sin(t * 17f) * 9f;
            float growl = Sine(t, baseFreq) * 0.5f + Sine(t, baseFreq * 2.01f) * 0.18f + Sine(t, baseFreq * 0.5f) * 0.2f;
            float noise = Noise(t * 0.6f) * 0.4f;
            float env = Mathf.Min(1f, t * 5f) * Mathf.Exp(-Mathf.Max(0f, t - 0.75f) * 2.5f);
            return (growl + noise) * env * 0.8f;
        }

        private static float PickupSample(float t)
        {
            float a = t < 0.16f ? Sine(t, 780f) * Mathf.Exp(-t * 22f) * 0.3f : 0f;
            float b = t >= 0.12f && t < 0.42f ? Sine(t - 0.12f, 1170f) * Mathf.Exp(-(t - 0.12f) * 12f) * 0.25f : 0f;
            return a + b;
        }

        private static float HealSample(float t)
        {
            float a = Sine(t, 523f) * Mathf.Exp(-t * 5f) * 0.18f;
            float b = Sine(t, 659f) * Mathf.Exp(-Mathf.Max(0f, t - 0.09f) * 5f) * 0.16f;
            float c = Sine(t, 784f) * Mathf.Exp(-Mathf.Max(0f, t - 0.18f) * 4f) * 0.14f;
            return a + b + c;
        }

        private static float VictorySample(float t)
        {
            float note = t < 0.38f ? 523f : t < 0.76f ? 659f : t < 1.15f ? 784f : 1046f;
            return (Sine(t, note) * 0.3f + Sine(t, note * 2f) * 0.08f) * Mathf.Exp(-Mathf.Max(0f, t - 1.2f) * 3f);
        }

        private static float WindSample(float t)
        {
            float slow = 0.55f + Mathf.Sin(t * 0.9f) * 0.25f + Mathf.Sin(t * 1.7f + 1.1f) * 0.12f;
            float n = Noise(t) * 0.13f + Noise(t * 0.33f) * 0.1f;
            return n * slow;
        }

        private static float BirdsSample(float t)
        {
            float v = 0f;
            float[] starts = { 0.1f, 0.55f, 1.1f, 1.75f };
            for (int i = 0; i < starts.Length; i++)
            {
                float u = t - starts[i];
                if (u < 0f || u > 0.28f) continue;
                float f = 1700f + i * 250f + Mathf.Sin(u * 55f) * 350f;
                v += Sine(u, f) * Mathf.Sin(Mathf.PI * u / 0.28f) * (0.07f - i * 0.01f);
            }
            return v;
        }

        private static Func<float, float> ShotSample(int index)
        {
            switch (index)
            {
                case 0:
                    return t => (Noise(t) * 0.6f + Sine(t, 180f - t * 500f) * 0.5f) * Mathf.Exp(-t * 35f);
                case 1:
                    return t => (Noise(t) * 0.5f + Sine(t, 260f - t * 700f) * 0.35f) * Mathf.Exp(-t * 48f);
                case 2:
                    return t => (Noise(t) * 0.7f + Sine(t, 90f - t * 90f) * 0.6f) * Mathf.Exp(-t * 16f);
                case 3:
                    return t => (Noise(t) * 0.55f + Sine(t, 220f - t * 400f) * 0.45f) * Mathf.Exp(-t * 30f);
                case 4:
                    return t => (Noise(t) * 0.8f + Sine(t, 130f - t * 80f) * 0.4f) * Mathf.Exp(-t * 9f) + Noise(t * 1.4f) * 0.18f * Mathf.Exp(-t * 5f);
                case 5:
                    return t => (Noise(t) * 0.45f + Sine(t, 300f - t * 700f) * 0.3f) * Mathf.Exp(-t * 55f);
                case 6:
                    return t => (Noise(t) * 0.6f + Sine(t, 110f - t * 60f) * 0.5f) * Mathf.Exp(-t * 12f) + Sine(t, 220f) * 0.2f * Mathf.Exp(-t * 8f);
                case 7:
                    return t => (Noise(t) * 0.5f + Sine(t, 400f - t * 900f) * 0.35f) * Mathf.Exp(-t * 70f);
                default:
                    return t => (Noise(t) * 0.45f + Sine(t, 300f - t * 700f) * 0.3f) * Mathf.Exp(-t * 55f);
            }
        }
    }
}
