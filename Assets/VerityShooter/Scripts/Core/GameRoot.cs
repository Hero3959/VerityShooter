using UnityEngine;
using VerityShooter.Audio;
using VerityShooter.Bosses;
using VerityShooter.Combat;
using VerityShooter.Entities;
using VerityShooter.Player;
using VerityShooter.UI;
using VerityShooter.Utils;
using VerityShooter.World;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VerityShooter.Core
{
    /// <summary>
    /// Entry point for the whole game. Builds the runtime world, player, UI and audio,
    /// owns the run lifecycle and exposes the small API the UI, boss and entities use.
    /// Because the scene is empty, a single GameRoot is created by RuntimeBootstrap.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Booting;
        public GameSettings Settings { get; private set; }
        public SaveData Save { get; private set; }
        public GameSession Session { get; private set; }
        public WorldBuilder World { get; private set; }
        public EntitySpawner Spawner { get; private set; }
        public WaveDirector Director { get; private set; }
        public LordVerityBoss Boss { get; private set; }
        public PlayerController Player { get; private set; }
        public UIManager UI { get; private set; }

        public Camera Camera => _playerCamera != null ? _playerCamera : _menuCamera;

        private Camera _menuCamera;
        private Camera _playerCamera;
        private CameraShake _shake;
        private WaveDirector _waveDirector;
        private float _menuAngle = 2.35f;
        private float _menuFocusY = 6f;
        private float _settingsSaveTimer;
        private bool _settingsDirty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Settings = SaveSystem.LoadSettings();
            Save = SaveSystem.LoadProgress();
            Session = new GameSession(Save);
            Session.BossUnlockedEvent += OnBossUnlocked;

            gameObject.AddComponent<InputPoller>();

            CreateMenuCamera();
            AudioManager.Create(transform).ApplySettings(Settings);
            VFXManager.Create(transform);

            QualityManager.Apply(Settings.Quality, _menuCamera, Settings);
            QualityManager.ApplyDisplay(Settings);
            World = WorldBuilder.Create(transform);
            _menuFocusY = World.VillageCenter.y + 5f;

            Spawner = EntitySpawner.Create(transform);
            WaveDirector director = WaveDirector.Create(transform);
            _waveDirector = director;
            Director = director;
            UI = UIManager.Create(this);

            AudioManager.Instance?.PlayMenuMusic();
            State = GameState.MainMenu;
            UI.ShowMainMenu();
            SetCursorLocked(false);
            Debug.Log("[VerityShooter] Boot complete. Press PLAY in the main menu.");

            if (QA.SmokeTest.Requested)
            {
                gameObject.AddComponent<QA.SmokeTest>().Begin(this);
            }
        }

        // ------------------------------------------------------------------ lifecycle

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            if (_settingsDirty)
            {
                _settingsSaveTimer -= unscaledDt;
                if (_settingsSaveTimer <= 0f) SaveSettingsNow();
            }

            switch (State)
            {
                case GameState.MainMenu:
                    UpdateMenuCamera(unscaledDt);
                    break;
                case GameState.Playing:
                    Session.Tick(Time.deltaTime);
                    if (InputAdapter.PausePressed && (UI == null || !UI.ModalOpen)) PauseGame();
                    if (InputAdapter.BossCheatPressed) SpawnBossCheat();
                    break;
                case GameState.Paused:
                    if (InputAdapter.PausePressed && (UI == null || !UI.ModalOpen)) ResumeGame();
                    break;
            }
        }

        private void UpdateMenuCamera(float dt)
        {
            if (_menuCamera == null) return;
            _menuAngle += dt * 0.018f;
            Vector3 focus = new Vector3(0f, _menuFocusY, 10f);
            Vector3 position = focus + new Vector3(Mathf.Sin(_menuAngle) * 96f, 29f, Mathf.Cos(_menuAngle) * 96f);
            float ground = World != null ? World.SampleHeight(position.x, position.z) : 0f;
            if (position.y < ground + 8f) position.y = ground + 8f;
            _menuCamera.transform.position = position;
            _menuCamera.transform.LookAt(focus + Vector3.up * 1.5f);
        }

        private void CreateMenuCamera()
        {
            GameObject go = new GameObject("Menu Camera");
            go.transform.SetParent(transform, false);
            _menuCamera = go.AddComponent<Camera>();
            _menuCamera.clearFlags = CameraClearFlags.Skybox;
            _menuCamera.fieldOfView = 58f;
            _menuCamera.nearClipPlane = 0.1f;
            _menuCamera.farClipPlane = 420f;
            _menuCamera.allowHDR = false;
            _menuCamera.allowMSAA = true;
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 26f, -96f);
            go.transform.LookAt(new Vector3(0f, 6f, 20f));
        }

        public void StartNewRun()
        {
            CleanupRun();
            Time.timeScale = 1f;
            Session.ResetRun();
            World?.ResetRunState();

            if (_menuCamera != null) _menuCamera.gameObject.SetActive(false);
            _playerCamera = CreatePlayerCamera();
            Player = PlayerFactory.Create(World.PlayerSpawn, _playerCamera, Settings);
            _shake = _playerCamera.GetComponent<CameraShake>();
            if (Player != null && Player.Health != null) Player.Health.Died += OnPlayerDied;

            if (UI != null)
            {
                UI.BindPlayer(Player);
                UI.ShowHud();
            }

            if (Player != null && Player.Weapons != null) Player.Weapons.RefillAll();
            QualityManager.Apply(Settings.Quality, _playerCamera, Settings);

            State = GameState.Playing;
            Spawner.SetRunActive(true);
            if (_waveDirector != null) _waveDirector.BeginRun();
            SetCursorLocked(true);
            AudioManager.Instance?.PlayGameMusic();
            AudioManager.Instance?.DuckMusic(false);
            Notify("Уничтожьте 15 верити, затем призовите Лорда Верити у алтаря в восточном лесу.", 6f);
            Debug.Log("[VerityShooter] Run started.");
        }

        private Camera CreatePlayerCamera()
        {
            GameObject go = new GameObject("Player Camera");
            go.transform.SetParent(transform, false);
            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = Settings != null ? Settings.fieldOfView : 74f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 380f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            go.AddComponent<CameraShake>();
            return camera;
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            if (Player != null) Player.ControlsEnabled = false;
            SetCursorLocked(false);
            AudioManager.Instance?.DuckMusic(true);
            if (UI != null) UI.ShowPause();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Time.timeScale = 1f;
            if (Player != null) Player.ControlsEnabled = true;
            SetCursorLocked(true);
            AudioManager.Instance?.DuckMusic(false);
            if (UI != null) UI.ResumeHud();
        }

        public void RestartRun()
        {
            StartNewRun();
        }

        public void ReturnToMenu()
        {
            CleanupRun();
            Time.timeScale = 1f;
            State = GameState.MainMenu;
            if (UI != null) UI.ShowMainMenu();
            AudioManager.Instance?.PlayMenuMusic();
            AudioManager.Instance?.DuckMusic(false);
            SetCursorLocked(false);
        }

        public void QuitGame()
        {
            SaveSettingsNow();
            if (Session != null) SaveSystem.SaveProgress(Save);
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CleanupRun()
        {
            if (Player != null && Player.Health != null) Player.Health.Died -= OnPlayerDied;

            if (Spawner != null) Spawner.SetRunActive(false);
            CombatRegistry.Boss = null;

            if (Boss != null)
            {
                Destroy(Boss.gameObject);
                Boss = null;
            }

            if (Player != null)
            {
                Destroy(Player.gameObject);
                Player = null;
                _playerCamera = null;
            }
            else if (_playerCamera != null)
            {
                Destroy(_playerCamera.gameObject);
                _playerCamera = null;
            }

            _shake = null;
            DestroyTransientObjects();

            if (_menuCamera != null) _menuCamera.gameObject.SetActive(true);
            SetCursorLocked(false);
        }

        private static void DestroyTransientObjects()
        {
            DestroyAll<Bomb>();
            DestroyAll<SlowZone>();
            DestroyAll<HealthOrb>();
            DestroyAll<Turret>();
            DestroyAll<HealStation>();
            DestroyAll<PulseRing>();
        }

        private static void DestroyAll<T>() where T : Component
        {
            T[] items = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) Object.Destroy(items[i].gameObject);
            }
        }

        private void OnPlayerDied()
        {
            if (State != GameState.Playing) return;
            State = GameState.GameOver;
            if (Player != null) Player.ControlsEnabled = false;
            Session.FinishRun(false);
            if (Spawner != null) Spawner.SetRunActive(false);
            SetCursorLocked(false);
            AudioManager.Instance?.PlaySfx("death", 0.8f, 0.9f);
            AudioManager.Instance?.DuckMusic(true);
            if (_shake != null) _shake.Shake(1f, 1f);
            if (UI != null) UI.ShowGameOver();
            Debug.Log("[VerityShooter] Player died.");
        }

        public void OnBossDefeated()
        {
            if (Session == null || Session.BossDefeated) return;
            Session.DefeatBoss();
            Boss = null;
            CombatRegistry.Boss = null;

            bool finalBoss = false;
            if (_waveDirector != null) finalBoss = _waveDirector.OnBossDefeated();

            if (finalBoss)
            {
                Session.FinishRun(true);
                if (State == GameState.Playing)
                {
                    State = GameState.Victory;
                    if (Player != null) Player.ControlsEnabled = false;
                    if (Spawner != null) Spawner.SetRunActive(false);
                    SetCursorLocked(false);
                    if (UI != null) UI.ShowVictory();
                    AudioManager.Instance?.PlaySfx("victory", 0.9f, 1f);
                    AudioManager.Instance?.DuckMusic(true);
                }
            }
            Debug.Log("[VerityShooter] Lord Verity defeated.");
        }

        public void ContinueEndless()
        {
            StartNewRun();
            if (_waveDirector != null) _waveDirector.BeginFromNext();
        }

        // ------------------------------------------------------------------ boss and kills

        public void StartBoss()
        {
            if (State != GameState.Playing) return;
            if (Boss != null && Boss.IsAlive) return;
            if (Session == null || !Session.BossUnlocked)
            {
                Notify("Алтарь ещё спит. Уничтожьте " + (Session != null ? Session.KillsRemainingForBoss : GameSession.KillsToBoss) + " верити.");
                return;
            }

            Vector3 position = World.BossArenaCenter + Vector3.up * 9f;
            Boss = LordVerityBoss.Create(position);
            CombatRegistry.Boss = Boss;
            Session.StartBoss();
            Notify("Лорд Верити пробудился! Битва началась.", 4.5f);
            ShakeCamera(0.8f, 1f);
            AudioManager.Instance?.Play3D("roar", position, 1f, 0.85f);
        }

        private void SpawnBossCheat()
        {
            if (State != GameState.Playing) return;
            if (Boss != null && Boss.IsAlive)
            {
                Notify("Лорд Верити уже здесь!", 2f);
                return;
            }
            PlayerController player = Player;
            Vector3 position = player != null ? player.transform.position + player.transform.forward * 12f + Vector3.up * 2f : Vector3.zero;
            Boss = LordVerityBoss.Create(position);
            CombatRegistry.Boss = Boss;
            Session.StartBoss();
            Notify("ЧИТ: Лорд Верити приручен!", 3f);
            ShakeCamera(0.8f, 1f);
            AudioManager.Instance?.Play3D("roar", position, 1f, 0.85f);
        }

        public void OnEntityKilled(VerityEntity entity)
        {
            if (State != GameState.Playing || Session == null || entity == null) return;
            EntityDefinition definition = entity.Definition;
            if (definition == null) return;
            Session.RegisterKill(definition.score, entity.IsMini);
            if (_waveDirector != null) _waveDirector.OnEntityKilled(entity);
        }

        private void OnBossUnlocked()
        {
            Notify("Алтарь в восточном лесу пробудился. Идите к нему!", 5f);
            AudioManager.Instance?.PlaySfx("victory", 0.45f, 0.82f);
        }

        // ------------------------------------------------------------------ economy

        public int AvailableCurrency
        {
            get
            {
                if (Save == null) return 0;
                int run = Session != null && !Session.Finished ? Session.RunVeritymani : 0;
                return Mathf.Max(0, Save.veritymani + run);
            }
        }

        public bool TryPurchaseWeapon(int slot, out string message)
        {
            message = null;
            if (Save == null || Session == null)
            {
                message = "Сохранение недоступно.";
                return false;
            }
            if (slot < 0 || slot >= GameContent.Weapons.Count)
            {
                message = "Неверный слот оружия.";
                return false;
            }

            WeaponDefinition weapon = GameContent.Weapons[slot];
            if (Save.IsWeaponUnlocked(slot))
            {
                message = "«" + weapon.displayName + "» уже куплено.";
                return false;
            }
            if (!TrySpend(weapon.price, out message)) return false;

            Save.UnlockWeapon(slot);
            SaveSystem.SaveProgress(Save);
            if (Player != null && Player.Weapons != null) Player.Weapons.RefreshUnlocks();
            message = "Куплено: «" + weapon.displayName + "».";
            return true;
        }

        public bool TryUpgradeWeapon(int slot, out string message)
        {
            message = null;
            if (slot < 0 || slot >= GameContent.Weapons.Count)
            {
                message = "Неверный слот оружия.";
                return false;
            }
            WeaponDefinition weapon = GameContent.Weapons[slot];
            int level = Save != null ? Save.GetWeaponLevel(slot) : 1;
            if (level >= weapon.maxLevel)
            {
                message = "«" + weapon.displayName + "» уже на максимальном уровне.";
                return false;
            }
            if (!TrySpend(weapon.UpgradeCost(level), out message)) return false;
            if (Save != null) Save.SetWeaponLevel(slot, level + 1);
            SaveSystem.SaveProgress(Save);
            if (Player != null && Player.Weapons != null) Player.Weapons.RefreshUnlocks();
            Notify("«" + weapon.displayName + "» улучшено до уровня " + (level + 1) + ".", 3f);
            return true;
        }

        public bool TryPurchaseItem(int id, out string message)
        {
            message = null;
            if (Save == null || Session == null)
            {
                message = "Сохранение недоступно.";
                return false;
            }

            ItemDefinition item = GameContent.GetItem(id);
            if (Save.IsItemUnlocked(item.id))
            {
                message = "«" + item.name + "» уже куплено.";
                return false;
            }
            if (!TrySpend(item.price, out message)) return false;

            Save.UnlockItem(item.id);
            SaveSystem.SaveProgress(Save);
            message = "Куплено: «" + item.name + "».";
            return true;
        }

        private bool TrySpend(int price, out string message)
        {
            message = null;
            if (price <= 0) return true;
            int available = AvailableCurrency;
            if (available < price)
            {
                message = "Недостаточно веритимани: нужно " + price + ", у вас " + available + ".";
                return false;
            }

            int run = Session != null && !Session.Finished ? Session.RunVeritymani : 0;
            int runPart = Mathf.Min(price, run);
            if (runPart > 0 && !Session.SpendRunCurrency(runPart))
            {
                message = "Не удалось списать веритимани.";
                return false;
            }

            int savedPart = price - runPart;
            if (savedPart > 0) Session.AddSavedCurrency(-savedPart);
            return true;
        }

        // ------------------------------------------------------------------ interface services

        public void ApplySettings()
        {
            if (Settings == null) return;
            AudioManager.Instance?.ApplySettings(Settings);
            QualityManager.ApplyDisplay(Settings);
            QualityManager.Apply(Settings.Quality, Camera, Settings);
            if (Player != null) Player.ApplySettings(Settings);
            _settingsDirty = true;
            _settingsSaveTimer = 0.35f;
        }

        public void ResetSettings()
        {
            if (Settings == null) return;
            GameSettings defaults = new GameSettings();
            Settings.mouseSensitivity = defaults.mouseSensitivity;
            Settings.verticalSensitivity = defaults.verticalSensitivity;
            Settings.invertY = defaults.invertY;
            Settings.masterVolume = defaults.masterVolume;
            Settings.musicVolume = defaults.musicVolume;
            Settings.sfxVolume = defaults.sfxVolume;
            Settings.fieldOfView = defaults.fieldOfView;
            Settings.quality = defaults.quality;
            Settings.headBob = defaults.headBob;
            Settings.showFps = defaults.showFps;
            Settings.resolutionWidth = defaults.resolutionWidth;
            Settings.resolutionHeight = defaults.resolutionHeight;
            Settings.fullscreenMode = defaults.fullscreenMode;
            Settings.vsync = defaults.vsync;
            Settings.fpsLimit = defaults.fpsLimit;
            ApplySettings();
            SaveSettingsNow();
        }

        private void SaveSettingsNow()
        {
            _settingsDirty = false;
            if (Settings != null) SaveSystem.SaveSettings(Settings);
        }

        public void Notify(string message, float duration = 3.2f)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (UI != null) UI.Toast(message, duration);
            else Debug.Log("[VerityShooter] " + message);
        }

        public void ShakeCamera(float amount, float duration = 0.25f)
        {
            if (_shake != null) _shake.Shake(amount, duration);
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && State == GameState.Playing) PauseGame();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveSettingsNow();
        }

        private void OnApplicationQuit()
        {
            SaveSettingsNow();
            if (Session != null) SaveSystem.SaveProgress(Save);
        }

        private void OnDestroy()
        {
            if (Session != null) Session.BossUnlockedEvent -= OnBossUnlocked;
            if (Player != null && Player.Health != null) Player.Health.Died -= OnPlayerDied;
            if (Instance == this) Instance = null;
        }
    }
}
