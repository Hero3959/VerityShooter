using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VerityShooter.Core;

namespace VerityShooter.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _music;
        private AudioSource _musicB;
        private AudioSource _ambient;
        private readonly List<AudioSource> _sfx3D = new List<AudioSource>();
        private int _sfxCursor;
        private AudioSource _ui;
        private GameSettings _settings;
        private AudioClip _menuMusic;
        private AudioClip _gameMusic;
        private float _nextBird;
        private Coroutine _fade;
        private bool _menuMode = true;

        public static AudioManager Create(Transform parent)
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            return go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            Instance = this;
            _music = CreateSource("MusicA", true, 0f);
            _musicB = CreateSource("MusicB", true, 0f);
            _ambient = CreateSource("Ambient", true, 0.0f);
            _ui = CreateSource("UI", false, 1f);
            for (int i = 0; i < 10; i++)
            {
                AudioSource src = CreateSource("SFX3D_" + i, false, 1f);
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1.5f;
                src.maxDistance = 48f;
                src.spread = 20f;
                _sfx3D.Add(src);
            }

            _menuMusic = Resources.Load<AudioClip>("Audio/menu_music");
            _gameMusic = Resources.Load<AudioClip>("Audio/game_music");
            ProceduralAudio.Preload();
            _ambient.clip = ProceduralAudio.Get("wind");
            _ambient.volume = 0.1f;
            _ambient.Play();
            _nextBird = Random.Range(6f, 14f);
        }

        private AudioSource CreateSource(string name, bool loop, float volume)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.volume = volume;
            src.spatialBlend = 0f;
            return src;
        }

        public void ApplySettings(GameSettings settings)
        {
            _settings = settings;
            AudioListener.volume = settings.masterVolume;
            UpdateVolumes();
        }

        private void UpdateVolumes()
        {
            if (_settings == null) return;
            float target = _settings.musicVolume * (_menuMode ? 0.42f : 0.5f);
            if (_music != null && _music.clip != null && _fade == null) _music.volume = target;
            if (_ambient != null) _ambient.volume = _settings.masterVolume * 0.11f;
            if (_ui != null) _ui.volume = _settings.sfxVolume;
        }

        public void PlayMenuMusic()
        {
            _menuMode = true;
            AudioClip clip = _menuMusic != null ? _menuMusic : ProceduralAudio.Get("wind");
            PlayMusic(clip, true);
            if (_ambient != null) _ambient.volume = 0.08f;
        }

        public void PlayGameMusic()
        {
            _menuMode = false;
            AudioClip clip = _gameMusic != null ? _gameMusic : ProceduralAudio.Get("wind");
            PlayMusic(clip, true);
            if (_ambient != null) _ambient.volume = 0.1f;
        }

        private void PlayMusic(AudioClip clip, bool loop)
        {
            if (clip == null) return;
            if (_music.clip == clip && _music.isPlaying) return;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(clip, loop));
        }

        private IEnumerator Crossfade(AudioClip clip, bool loop)
        {
            float target = _settings != null ? _settings.musicVolume * (_menuMode ? 0.42f : 0.5f) : 0.3f;
            float start = _music.volume;
            _musicB.clip = _music.clip;
            _musicB.volume = start;
            _musicB.loop = loop;
            if (_musicB.clip != null) _musicB.Play();
            _music.clip = clip;
            _music.loop = loop;
            _music.volume = 0f;
            _music.Play();

            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 1.1f);
                _music.volume = Mathf.Lerp(0f, target, u);
                _musicB.volume = Mathf.Lerp(start, 0f, u);
                yield return null;
            }
            _musicB.Stop();
            _fade = null;
        }

        public void DuckMusic(bool paused)
        {
            if (_music != null)
            {
                float target = paused ? 0.12f : ((_settings != null ? _settings.musicVolume : 0.55f) * (_menuMode ? 0.42f : 0.5f));
                _music.volume = target;
            }
        }

        public void PlayUi()
        {
            PlaySfx("click", 0.7f, Random.Range(0.96f, 1.04f));
        }

        public void PlaySfx(string key, float volume = 1f, float pitch = 1f)
        {
            AudioClip clip = ProceduralAudio.Get(key);
            if (clip == null || _ui == null) return;
            _ui.pitch = pitch;
            _ui.volume = Mathf.Clamp01(volume) * (_settings != null ? _settings.sfxVolume : 0.8f);
            _ui.PlayOneShot(clip);
        }

        public void Play3D(string key, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            AudioClip clip = ProceduralAudio.Get(key);
            if (clip == null || _sfx3D.Count == 0) return;
            AudioSource src = _sfx3D[_sfxCursor++ % _sfx3D.Count];
            src.transform.position = position;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(volume) * (_settings != null ? _settings.sfxVolume : 0.8f);
            src.PlayOneShot(clip);
        }

        public void StopAll()
        {
            if (_music != null) _music.Stop();
            if (_musicB != null) _musicB.Stop();
            for (int i = 0; i < _sfx3D.Count; i++) _sfx3D[i].Stop();
        }

        private void Update()
        {
            if (_ambient != null && !_ambient.isPlaying)
            {
                _ambient.clip = ProceduralAudio.Get("wind");
                _ambient.Play();
            }

            if (Time.timeScale <= 0f) return;
            _nextBird -= Time.deltaTime;
            if (_nextBird <= 0f)
            {
                _nextBird = Random.Range(8f, 22f);
                if (Camera.main != null)
                {
                    Vector3 p = Camera.main.transform.position + Random.insideUnitSphere * 18f;
                    p.y = Camera.main.transform.position.y + Random.Range(3f, 9f);
                    Play3D("birds", p, 0.35f, Random.Range(0.9f, 1.15f));
                }
            }
        }
    }
}
