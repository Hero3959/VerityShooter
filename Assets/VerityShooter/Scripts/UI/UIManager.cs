using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VerityShooter.Audio;
using VerityShooter.Bosses;
using VerityShooter.Combat;
using VerityShooter.Core;
using VerityShooter.Entities;
using VerityShooter.Player;
using VerityShooter.Utils;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace VerityShooter.UI
{
    /// <summary>
    /// Builds and drives the entire interface at runtime: main menu, HUD, pause,
    /// settings, armory, death and victory screens. No prefabs or scene assets required.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private GameRoot _game;
        private Canvas _canvas;

        private RectTransform _hud;
        private RectTransform _menu;
        private RectTransform _pause;
        private RectTransform _gameOver;
        private RectTransform _victory;
        private RectTransform _settings;
        private RectTransform _armory;

        private UiLabel _menuStats;
        private UiLabel _pauseStats;
        private UiLabel _objectiveBody;
        private UiLabel _waveText;
        private UiLabel _waveRemainingText;
        private UiLabel _healthText;
        private UiLabel _ammoText;
        private UiLabel _weaponText;
        private UiLabel _scoreText;
        private UiLabel _currencyText;
        private UiLabel _timerText;
        private UiLabel _bossName;
        private UiLabel _promptText;
        private UiLabel _toastText;
        private UiLabel _fpsText;
        private UiLabel _gameOverStats;
        private UiLabel _victoryStats;
        private UiLabel _armoryCurrency;

        private Image _healthFill;
        private Image _bossFill;
        private Image _damageVignette;
        private Image[] _hitLines;
        private Image[] _slotImages;
        private UiLabel[] _slotLabels;
        private Button[] _slotButtons;

        private RectTransform _promptPanel;
        private RectTransform _bossPanel;
        private RectTransform _toastPanel;
        private CanvasGroup _toastGroup;
        private CanvasGroup _hudGroup;
        private CanvasGroup _crosshairGroup;

        private readonly List<UiLabel> _weaponStatus = new List<UiLabel>();
        private readonly List<Button> _weaponBuy = new List<Button>();
        private readonly List<UiLabel> _weaponBuyLabels = new List<UiLabel>();
        private readonly UiLabel[] _itemStatus = new UiLabel[3];
        private readonly Button[] _itemBuy = new Button[3];
        private readonly UiLabel[] _itemBuyLabels = new UiLabel[3];
        private readonly Image[] _qualityButtons = new Image[3];

        private Slider _setSensX;
        private Slider _setSensY;
        private Slider _setFov;
        private Slider _setMaster;
        private Slider _setMusic;
        private Slider _setSfx;
        private UiLabel _setSensXValue;
        private UiLabel _setSensYValue;
        private UiLabel _setFovValue;
        private UiLabel _setMasterValue;
        private UiLabel _setMusicValue;
        private UiLabel _setSfxValue;
        private Toggle _setInvert;
        private Toggle _setBob;
        private Toggle _setShowFps;
        private Toggle _setVsync;
        private Button _setResolution;
        private Button _setFullscreen;
        private Button _setFpsCap;
        private UiLabel _setResolutionValue;
        private UiLabel _setFullscreenValue;
        private UiLabel _setFpsCapValue;
        private readonly List<Vector2Int> _resolutionOptions = new List<Vector2Int>();

        private float _toastTimer;
        private float _toastDuration;
        private float _damageFlash;
        private float _hitFlash;
        private float _fpsTimer;
        private int _lastHealth = -1;
        private int _lastAmmo = -1;
        private int _lastWeapon = -1;
        private int _lastKills = -1;
        private int _lastScore = -1;
        private int _lastCurrency = -1;
        private int _lastBossHp = -1;
        private bool _browsingArmoryFromPause;
        private bool _settingsFromPause;

        private PlayerController _boundPlayer;
        private PlayerHealth _boundHealth;

        public bool ModalOpen => (_settings != null && _settings.gameObject.activeSelf) ||
                                 (_armory != null && _armory.gameObject.activeSelf);

        public static UIManager Create(GameRoot game)
        {
            GameObject go = new GameObject("Interface");
            go.transform.SetParent(game.transform, false);
            UIManager ui = go.AddComponent<UIManager>();
            ui.Build(game);
            return ui;
        }

        private void Build(GameRoot game)
        {
            _game = game;
            UiFactory.EnsureInitialised();
            CreateCanvasAndEventSystem();
            BuildHud();
            BuildMainMenu();
            BuildPause();
            BuildSettings();
            BuildArmory();
            BuildGameOver();
            BuildVictory();
            HideAll();
            VFXManager.HitConfirmed += OnHitConfirmed;
        }

        private void CreateCanvasAndEventSystem()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
                esGo.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                InputSystemUIInputModule module = esGo.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
#else
                esGo.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        // ------------------------------------------------------------------ screens

        private RectTransform Screen(string name)
        {
            RectTransform rt = UiFactory.Stretch(name, _canvas.transform);
            CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            rt.gameObject.SetActive(false);
            return rt;
        }

        private void HideAll()
        {
            _hud.gameObject.SetActive(false);
            _menu.gameObject.SetActive(false);
            _pause.gameObject.SetActive(false);
            _gameOver.gameObject.SetActive(false);
            _victory.gameObject.SetActive(false);
            _settings.gameObject.SetActive(false);
            _armory.gameObject.SetActive(false);
        }

        private RectTransform TopLeft(string name, Transform parent, float x, float y, float w, float h)
        {
            RectTransform rt = UiFactory.Rect(name, parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private RectTransform Center(string name, Transform parent, float x, float y, float w, float h)
        {
            RectTransform rt = UiFactory.Rect(name, parent);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private RectTransform Wrap(string name, Transform parent, float w, float h)
        {
            RectTransform rt = UiFactory.Rect(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private UiLabel AddText(string name, Transform parent, string text, int size, Color color, UiAlign align, float w, float h, float x, float y)
        {
            UiLabel label = UiFactory.MakeLabel(name, parent, text, size, color, align);
            RectTransform rt = label.Rect;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return label;
        }

        // ------------------------------------------------------------------ HUD

        private void BuildHud()
        {
            _hud = Screen("HUD");
            _hudGroup = _hud.GetComponent<CanvasGroup>();

            _damageVignette = UiFactory.MakePanel("DamageVignette", _hud, new Color(1f, 1f, 1f, 0f), TextureFactory.DamageVignette(256));
            RectTransform vignette = _damageVignette.rectTransform;
            vignette.anchorMin = Vector2.zero;
            vignette.anchorMax = Vector2.one;
            vignette.offsetMin = Vector2.zero;
            vignette.offsetMax = Vector2.zero;
            _damageVignette.type = Image.Type.Simple;
            _damageVignette.raycastTarget = false;

            RectTransform crosshair = Center("Crosshair", _hud, 0f, 0f, 80f, 80f);
            _crosshairGroup = crosshair.gameObject.AddComponent<CanvasGroup>();
            _crosshairGroup.blocksRaycasts = false;
            Image dot = UiFactory.MakePanel("Dot", crosshair, new Color(1f, 1f, 1f, 0.9f), TextureFactory.CircleSprite(16));
            dot.rectTransform.sizeDelta = new Vector2(4f, 4f);
            dot.rectTransform.anchoredPosition = Vector2.zero;
            CreateCrosshairArm(crosshair, new Vector2(0f, 14f), new Vector2(2f, 12f));
            CreateCrosshairArm(crosshair, new Vector2(0f, -14f), new Vector2(2f, 12f));
            CreateCrosshairArm(crosshair, new Vector2(14f, 0f), new Vector2(12f, 2f));
            CreateCrosshairArm(crosshair, new Vector2(-14f, 0f), new Vector2(12f, 2f));

            _hitLines = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Image line = UiFactory.MakePanel("Hit_" + i, crosshair, new Color(1f, 0.9f, 0.3f, 0f));
                RectTransform rt = line.rectTransform;
                rt.sizeDelta = new Vector2(16f, 3f);
                float sx = (i == 0 || i == 3) ? 1f : -1f;
                float sy = (i < 2) ? 1f : -1f;
                rt.anchoredPosition = new Vector2(13f * sx, 13f * sy);
                rt.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 45f : -45f);
                _hitLines[i] = line;
            }

            // Objective card
            RectTransform objective = TopLeft("Objective", _hud, 34f, 30f, 430f, 148f);
            UiFactory.MakePanel("Bg", objective, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(430f, 148f);
            AddText("Title", objective, "ЦЕЛЬ", 18, UiTheme.Yellow, UiAlign.Left, 390f, 24f, 20f, 12f).Bold = true;
            _objectiveBody = AddText("Body", objective, "", 21, UiTheme.Paper, UiAlign.Left, 390f, 96f, 20f, 42f);
            _objectiveBody.Bold = true;

            // Wave counter
            RectTransform wave = TopLeft("Wave", _hud, 34f, 196f, 430f, 64f);
            UiFactory.MakePanel("Bg", wave, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(430f, 64f);
            _waveText = AddText("Title", wave, "ВОЛНА", 20, UiTheme.Muted, UiAlign.Left, 390f, 28f, 20f, 8f);
            _waveRemainingText = AddText("Body", wave, "", 22, UiTheme.Paper, UiAlign.Left, 390f, 42f, 20f, 36f);

            // Score card
            RectTransform score = UiFactory.Rect("Score", _hud);
            score.anchorMin = new Vector2(1f, 1f);
            score.anchorMax = new Vector2(1f, 1f);
            score.pivot = new Vector2(1f, 1f);
            score.anchoredPosition = new Vector2(-34f, -30f);
            score.sizeDelta = new Vector2(320f, 128f);
            UiFactory.MakePanel("Bg", score, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(320f, 128f);
            _scoreText = AddText("Score", score, "0", 34, UiTheme.Paper, UiAlign.Right, 280f, 44f, 20f, 10f);
            _currencyText = AddText("Currency", score, "0", 20, UiTheme.Yellow, UiAlign.Right, 280f, 30f, 20f, 58f);
            _timerText = AddText("Timer", score, "00:00", 18, UiTheme.Muted, UiAlign.Right, 280f, 26f, 20f, 92f);
            _fpsText = AddText("Fps", score, "", 16, UiTheme.Muted, UiAlign.Right, 280f, 22f, 20f, 122f);

            // Health
            RectTransform health = TopLeft("Health", _hud, 34f, 926f, 380f, 128f);
            UiFactory.MakePanel("Bg", health, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(380f, 128f);
            AddText("Label", health, "ЗДОРОВЬЕ", 17, UiTheme.Muted, UiAlign.Left, 200f, 24f, 20f, 12f);
            _healthText = AddText("Value", health, "100", 30, UiTheme.Paper, UiAlign.Right, 120f, 32f, 240f, 8f);
            Image healthBg = UiFactory.MakeBar("HealthBar", health, new Color(0.04f, 0.06f, 0.05f, 0.9f), UiTheme.Leaf, out _healthFill);
            RectTransform hb = healthBg.rectTransform;
            hb.anchorMin = new Vector2(0f, 0f);
            hb.anchorMax = new Vector2(1f, 0f);
            hb.pivot = new Vector2(0.5f, 0f);
            hb.offsetMin = new Vector2(18f, 42f);
            hb.offsetMax = new Vector2(-18f, 74f);
            AddText("Hint", health, "ESC — пауза   •   E — взаимодействие   •   V — чит: Лорд Верити", 15, UiTheme.Muted, UiAlign.Left, 420f, 22f, 20f, 94f);

            // Ammo
            RectTransform ammo = UiFactory.Rect("Ammo", _hud);
            ammo.anchorMin = new Vector2(1f, 0f);
            ammo.anchorMax = new Vector2(1f, 0f);
            ammo.pivot = new Vector2(1f, 0f);
            ammo.anchoredPosition = new Vector2(-34f, 30f);
            ammo.sizeDelta = new Vector2(330f, 128f);
            UiFactory.MakePanel("Bg", ammo, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(330f, 128f);
            _weaponText = AddText("Weapon", ammo, "ПИСТОЛЕТ", 18, UiTheme.Muted, UiAlign.Left, 290f, 26f, 20f, 12f);
            _ammoText = AddText("Ammo", ammo, "12 / ∞", 44, UiTheme.Paper, UiAlign.Right, 290f, 56f, 20f, 36f);
            AddText("Tip", ammo, "R — перезарядка", 15, UiTheme.Muted, UiAlign.Right, 290f, 22f, 20f, 96f);

            // Weapon slots
            RectTransform slots = Center("Slots", _hud, 0f, -0.5f * 0f, 680f, 66f);
            RectTransform slotsRt = slots;
            slotsRt.anchorMin = new Vector2(0.5f, 0f);
            slotsRt.anchorMax = new Vector2(0.5f, 0f);
            slotsRt.pivot = new Vector2(0.5f, 0f);
            slotsRt.anchoredPosition = new Vector2(0f, 30f);
            slotsRt.sizeDelta = new Vector2(680f, 66f);

            _slotImages = new Image[6];
            _slotLabels = new UiLabel[6];
            _slotButtons = new Button[6];
            for (int i = 0; i < 6; i++)
            {
                int slot = i;
                Image bg = UiFactory.MakePanel("Slot" + i, slots, new Color(0.07f, 0.1f, 0.08f, 0.72f));
                RectTransform rt = bg.rectTransform;
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(104f, 58f);
                rt.anchoredPosition = new Vector2(i * 112f, 0f);
                bg.raycastTarget = true;
                Button button = bg.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayUi();
                    if (_game != null && _game.Player != null) _game.Player.Weapons.TrySwitch(slot);
                });
                _slotButtons[i] = button;
                _slotImages[i] = bg;
                _slotLabels[i] = UiFactory.MakeLabel("Text", rt, (i + 1) + "\n" + ShortWeaponName(i), 15, UiTheme.Muted, UiAlign.Center);
                RectTransform lr = _slotLabels[i].Rect;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = new Vector2(4f, 4f);
                lr.offsetMax = new Vector2(-4f, -4f);
            }

            // Interaction prompt
            _promptPanel = Center("Prompt", _hud, 0f, -110f, 520f, 48f);
            UiFactory.MakePanel("Bg", _promptPanel, new Color(0.05f, 0.08f, 0.06f, 0.88f)).rectTransform.sizeDelta = new Vector2(520f, 48f);
            _promptText = AddText("Text", _promptPanel, "", 20, UiTheme.Paper, UiAlign.Center, 490f, 36f, 15f, 6f);
            _promptPanel.gameObject.SetActive(false);

            // Boss bar
            _bossPanel = Center("BossBar", _hud, 0f, 430f, 720f, 96f);
            UiFactory.MakePanel("Bg", _bossPanel, new Color(0.05f, 0.03f, 0.07f, 0.86f)).rectTransform.sizeDelta = new Vector2(720f, 96f);
            _bossName = AddText("Name", _bossPanel, "ЛОРД ВЕРИТИ", 20, UiTheme.Yellow, UiAlign.Center, 680f, 28f, 20f, 8f);
            Image bossBg = UiFactory.MakeBar("Bar", _bossPanel, new Color(0.03f, 0.02f, 0.04f, 0.95f), UiTheme.Purple, out _bossFill);
            RectTransform bb = bossBg.rectTransform;
            bb.anchorMin = new Vector2(0f, 1f);
            bb.anchorMax = new Vector2(1f, 1f);
            bb.pivot = new Vector2(0.5f, 1f);
            bb.offsetMin = new Vector2(20f, -68f);
            bb.offsetMax = new Vector2(-20f, -38f);
            _bossPanel.gameObject.SetActive(false);

            // Toast
            _toastPanel = Center("Toast", _hud, 0f, 330f, 760f, 54f);
            UiFactory.MakePanel("Bg", _toastPanel, new Color(0.06f, 0.09f, 0.07f, 0.92f)).rectTransform.sizeDelta = new Vector2(760f, 54f);
            _toastText = AddText("Text", _toastPanel, "", 20, UiTheme.Paper, UiAlign.Center, 730f, 42f, 15f, 6f);
            _toastGroup = _toastPanel.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastPanel.gameObject.SetActive(false);
        }

        private void CreateCrosshairArm(RectTransform parent, Vector2 position, Vector2 size)
        {
            Image arm = UiFactory.MakePanel("Arm", parent, new Color(1f, 1f, 1f, 0.82f));
            arm.rectTransform.sizeDelta = size;
            arm.rectTransform.anchoredPosition = position;
        }

        private static string ShortWeaponName(int slot)
        {
            switch (slot)
            {
                case 0: return "ПИСТ";
                case 1: return "АВТО";
                case 2: return "ДРОБ";
                case 3: return "ВИНТ";
                case 4: return "СНАЙП";
                case 5: return "МИНИ";
                default: return "?";
            }
        }

        // ------------------------------------------------------------------ menu

        private void BuildMainMenu()
        {
            _menu = Screen("MainMenu");
            Image gradient = UiFactory.MakePanel("Backdrop", _menu, Color.white,
                TextureFactory.GradientSprite(new Color(0.02f, 0.05f, 0.03f, 0.94f), new Color(0.02f, 0.05f, 0.03f, 0.12f), 8, 256));
            RectTransform gr = gradient.rectTransform;
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = Vector2.zero;
            gr.offsetMax = Vector2.zero;
            gradient.type = Image.Type.Simple;

            RectTransform panel = TopLeft("MenuPanel", _menu, 80f, 92f, 560f, 896f);
            UiFactory.MakePanel("Bg", panel, new Color(0.055f, 0.085f, 0.065f, 0.9f)).rectTransform.sizeDelta = new Vector2(560f, 896f);

            AddText("Kicker", panel, "FAN REMAKE  •  UNITY 6", 16, UiTheme.Yellow, UiAlign.Left, 480f, 26f, 40f, 44f);
            UiLabel title = AddText("Title", panel, "VERITY\nSHOOTER", 82, UiTheme.Paper, UiAlign.Left, 480f, 190f, 38f, 80f);
            title.Bold = true;
            AddText("Subtitle", panel, "Лесная охота на жёлтых верити", 22, UiTheme.Muted, UiAlign.Left, 480f, 34f, 40f, 282f);

            float y = 356f;
            Button play = UiFactory.MakeButton("Play", panel, "ИГРАТЬ", () => _game.StartNewRun(), 30, true, 66f);
            Place(play.GetComponent<RectTransform>(), 40f, y, 480f, 66f);
            Button armory = UiFactory.MakeButton("Armory", panel, "АРСЕНАЛ", OpenArmoryFromMenu, 26, false, 58f);
            Place(armory.GetComponent<RectTransform>(), 40f, y + 82f, 480f, 58f);
            Button settings = UiFactory.MakeButton("Settings", panel, "НАСТРОЙКИ", OpenSettingsFromMenu, 26, false, 58f);
            Place(settings.GetComponent<RectTransform>(), 40f, y + 152f, 480f, 58f);
            Button quit = UiFactory.MakeButton("Quit", panel, "ВЫХОД", () => _game.QuitGame(), 24, false, 52f);
            Place(quit.GetComponent<RectTransform>(), 40f, y + 222f, 480f, 52f);

            _menuStats = AddText("Stats", panel, "", 19, UiTheme.Muted, UiAlign.Left, 480f, 130f, 40f, 682f);
            AddText("Controls", panel, "WASD — движение   •   ПРОБЕЛ — прыжок\nSHIFT — бег   •   CTRL — присесть   •   ЛКМ — огонь\n1–6 — оружие   •   R — перезарядка   •   E — действие", 15, UiTheme.Muted, UiAlign.Left, 480f, 90f, 40f, 802f);

            RectTransform credit = UiFactory.Rect("Credit", _menu);
            credit.anchorMin = new Vector2(1f, 0f);
            credit.anchorMax = new Vector2(1f, 0f);
            credit.pivot = new Vector2(1f, 0f);
            credit.anchoredPosition = new Vector2(-36f, 24f);
            credit.sizeDelta = new Vector2(900f, 30f);
            UiLabel creditLabel = UiFactory.MakeLabel("Text", credit, "Неофициальный ремейк. Оригинальная музыка и лицо верити взяты из APK. Модель Лорда Верити — Sketchfab (MostafaHeshamOfficial).", 14, new Color(0.85f, 0.88f, 0.8f, 0.55f), UiAlign.Right);
            RectTransform cl = creditLabel.Rect;
            cl.anchorMin = Vector2.zero;
            cl.anchorMax = Vector2.one;
            cl.offsetMin = Vector2.zero;
            cl.offsetMax = Vector2.zero;
        }

        private void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // ------------------------------------------------------------------ pause

        private void BuildPause()
        {
            _pause = Screen("Pause");
            Image dim = UiFactory.MakePanel("Dim", _pause, new Color(0f, 0f, 0f, 0.58f), UiFactory.WhiteSprite);
            RectTransform dr = dim.rectTransform;
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            RectTransform panel = Center("Panel", _pause, 0f, 0f, 620f, 820f);
            UiFactory.MakePanel("Bg", panel, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(620f, 820f);
            UiLabel title = AddText("Title", panel, "ПАУЗА", 54, UiTheme.Paper, UiAlign.Center, 560f, 70f, 30f, 28f);
            title.Bold = true;
            _pauseStats = AddText("Stats", panel, "", 18, UiTheme.Muted, UiAlign.Center, 540f, 90f, 40f, 104f);

            float y = 210f;
            Button resume = UiFactory.MakeButton("Resume", panel, "ПРОДОЛЖИТЬ", () => _game.ResumeGame(), 27, true, 62f);
            Place(resume.GetComponent<RectTransform>(), 70f, y, 480f, 62f);
            Button armory = UiFactory.MakeButton("Armory", panel, "АРСЕНАЛ", OpenArmoryFromPause, 24, false, 54f);
            Place(armory.GetComponent<RectTransform>(), 70f, y + 76f, 480f, 54f);
            Button settings = UiFactory.MakeButton("Settings", panel, "НАСТРОЙКИ", OpenSettingsFromPause, 24, false, 54f);
            Place(settings.GetComponent<RectTransform>(), 70f, y + 142f, 480f, 54f);
            Button restart = UiFactory.MakeButton("Restart", panel, "НАЧАТЬ ЗАНОВО", () => _game.RestartRun(), 24, false, 54f);
            Place(restart.GetComponent<RectTransform>(), 70f, y + 208f, 480f, 54f);
            Button menu = UiFactory.MakeButton("Menu", panel, "В ГЛАВНОЕ МЕНЮ", () => _game.ReturnToMenu(), 24, false, 54f);
            Place(menu.GetComponent<RectTransform>(), 70f, y + 274f, 480f, 54f);
            Button quit = UiFactory.MakeButton("Quit", panel, "ВЫХОД", () => _game.QuitGame(), 22, false, 48f);
            Place(quit.GetComponent<RectTransform>(), 70f, y + 340f, 480f, 48f);

            AddText("Hint", panel, "Цель: уничтожьте 15 верити, затем активируйте алтарь\nв восточном лесу и победите Лорда Верити.", 16, UiTheme.Muted, UiAlign.Center, 540f, 60f, 40f, 720f);
        }

        // ------------------------------------------------------------------ settings

        private void BuildSettings()
        {
            _settings = ModalScreen("Settings", 1180f, 1000f, out RectTransform content);
            AddText("Title", content, "НАСТРОЙКИ", 44, UiTheme.Paper, UiAlign.Left, 500f, 56f, 42f, 24f).Bold = true;
            Button close = UiFactory.MakeButton("Close", content, "НАЗАД", CloseSettings, 22, false, 50f);
            Place(close.GetComponent<RectTransform>(), 980f, 22f, 160f, 50f);

            AddText("SoundHeader", content, "ЗВУК", 20, UiTheme.Yellow, UiAlign.Left, 300f, 28f, 42f, 92f).Bold = true;
            _setMaster = AddSliderRow(content, "Общая громкость", 42f, 126f, 520f, 0f, 1f,
                _game.Settings.masterVolume, false, value =>
                {
                    _game.Settings.masterVolume = value;
                    _game.ApplySettings();
                }, "0%", out _setMasterValue);
            _setMusic = AddSliderRow(content, "Музыка", 42f, 202f, 520f, 0f, 1f,
                _game.Settings.musicVolume, false, value =>
                {
                    _game.Settings.musicVolume = value;
                    _game.ApplySettings();
                }, "0%", out _setMusicValue);
            _setSfx = AddSliderRow(content, "Звуковые эффекты", 42f, 278f, 520f, 0f, 1f,
                _game.Settings.sfxVolume, false, value =>
                {
                    _game.Settings.sfxVolume = value;
                    _game.ApplySettings();
                }, "0%", out _setSfxValue);

            AddText("ControlsHeader", content, "УПРАВЛЕНИЕ", 20, UiTheme.Yellow, UiAlign.Left, 300f, 28f, 620f, 92f).Bold = true;
            _setSensX = AddSliderRow(content, "Чувствительность по X", 620f, 126f, 500f, 0.15f, 3f,
                _game.Settings.mouseSensitivity, false, value =>
                {
                    _game.Settings.mouseSensitivity = value;
                    _game.ApplySettings();
                }, "0.00", out _setSensXValue);
            _setSensY = AddSliderRow(content, "Чувствительность по Y", 620f, 202f, 500f, 0.15f, 3f,
                _game.Settings.verticalSensitivity, false, value =>
                {
                    _game.Settings.verticalSensitivity = value;
                    _game.ApplySettings();
                }, "0.00", out _setSensYValue);
            _setFov = AddSliderRow(content, "Поле зрения", 620f, 278f, 500f, 60f, 100f,
                _game.Settings.fieldOfView, true, value =>
                {
                    _game.Settings.fieldOfView = Mathf.Round(value);
                    _game.ApplySettings();
                }, "0", out _setFovValue);

            AddText("DisplayHeader", content, "ГРАФИКА И ЭКРАН", 20, UiTheme.Yellow, UiAlign.Left, 400f, 28f, 42f, 366f).Bold = true;

            AddText("QualityLabel", content, "Качество графики", 21, UiTheme.Paper, UiAlign.Left, 300f, 30f, 42f, 404f);
            for (int i = 0; i < 3; i++)
            {
                int quality = i;
                string[] names = { "НИЗКОЕ", "СРЕДНЕЕ", "ВЫСОКОЕ" };
                Button button = UiFactory.MakeButton("Quality" + i, content, names[i], () =>
                {
                    _game.Settings.quality = quality;
                    _game.ApplySettings();
                    RefreshQualityButtons();
                }, 18, false, 44f);
                Place(button.GetComponent<RectTransform>(), 620f + i * 180f, 396f, 170f, 44f);
                _qualityButtons[i] = button.GetComponent<Image>();
            }

            AddText("ResolutionLabel", content, "Разрешение экрана", 21, UiTheme.Paper, UiAlign.Left, 300f, 30f, 42f, 460f);
            _setResolution = UiFactory.MakeButton("Resolution", content, "", () => CycleResolution(1), 19, false, 44f);
            Place(_setResolution.GetComponent<RectTransform>(), 620f, 452f, 500f, 44f);
            _setResolutionValue = _setResolution.GetComponentInChildren<UiLabel>();

            AddText("FullscreenLabel", content, "Режим экрана", 21, UiTheme.Paper, UiAlign.Left, 300f, 30f, 42f, 516f);
            _setFullscreen = UiFactory.MakeButton("Fullscreen", content, "", () => CycleFullscreen(), 19, false, 44f);
            Place(_setFullscreen.GetComponent<RectTransform>(), 620f, 508f, 500f, 44f);
            _setFullscreenValue = _setFullscreen.GetComponentInChildren<UiLabel>();

            AddText("VsyncLabel", content, "Вертикальная синхронизация", 21, UiTheme.Paper, UiAlign.Left, 520f, 30f, 42f, 574f);
            _setVsync = UiFactory.MakeToggle("VsyncToggle", content, "", _game.Settings.vsync, value =>
            {
                _game.Settings.vsync = value;
                _game.ApplySettings();
                RefreshSettingsControls();
            });
            Place(_setVsync.GetComponent<RectTransform>(), 620f, 570f, 50f, 34f);

            AddText("FpsCapLabel", content, "Ограничение FPS", 21, UiTheme.Paper, UiAlign.Left, 300f, 30f, 42f, 630f);
            _setFpsCap = UiFactory.MakeButton("FpsCap", content, "", () => CycleFpsCap(), 19, false, 44f);
            Place(_setFpsCap.GetComponent<RectTransform>(), 620f, 622f, 500f, 44f);
            _setFpsCapValue = _setFpsCap.GetComponentInChildren<UiLabel>();

            AddText("InvertLabel", content, "Инвертировать ось Y", 21, UiTheme.Paper, UiAlign.Left, 400f, 30f, 42f, 688f);
            _setInvert = UiFactory.MakeToggle("InvertToggle", content, "", _game.Settings.invertY, value =>
            {
                _game.Settings.invertY = value;
                _game.ApplySettings();
            });
            Place(_setInvert.GetComponent<RectTransform>(), 620f, 684f, 50f, 34f);

            AddText("BobLabel", content, "Покачивание камеры", 21, UiTheme.Paper, UiAlign.Left, 400f, 30f, 42f, 744f);
            _setBob = UiFactory.MakeToggle("BobToggle", content, "", _game.Settings.headBob, value =>
            {
                _game.Settings.headBob = value;
                _game.ApplySettings();
            });
            Place(_setBob.GetComponent<RectTransform>(), 620f, 740f, 50f, 34f);

            AddText("ShowFpsLabel", content, "Показывать FPS", 21, UiTheme.Paper, UiAlign.Left, 400f, 30f, 42f, 800f);
            _setShowFps = UiFactory.MakeToggle("FpsToggle", content, "", _game.Settings.showFps, value =>
            {
                _game.Settings.showFps = value;
                _game.ApplySettings();
            });
            Place(_setShowFps.GetComponent<RectTransform>(), 620f, 796f, 50f, 34f);

            Button reset = UiFactory.MakeButton("Reset", content, "СБРОСИТЬ НАСТРОЙКИ", () =>
            {
                _game.ResetSettings();
                RefreshSettingsControls();
                RefreshQualityButtons();
                Toast("Настройки сброшены к значениям по умолчанию.", 2.4f);
            }, 18, false, 50f);
            Place(reset.GetComponent<RectTransform>(), 42f, 872f, 330f, 50f);
            AddText("Note", content,
                "Изменения применяются сразу и сохраняются автоматически. Ограничение FPS действует, когда VSync выключен.",
                15, UiTheme.Muted, UiAlign.Left, 740f, 44f, 400f, 876f);

            // Credits & developer link
            AddText("DevTitle", content, "РАЗРАБОТЧИК", 20, UiTheme.Yellow, UiAlign.Left, 400f, 28f, 42f, 924f).Bold = true;
            AddText("DevName", content, "Hero3959", 22, UiTheme.Paper, UiAlign.Left, 400f, 30f, 42f, 952f).Bold = true;
            Button github = UiFactory.MakeButton("GitHub", content, "GITHUB: HERO3959", OpenDeveloperGitHub, 18, false, 44f);
            Place(github.GetComponent<RectTransform>(), 500f, 930f, 340f, 50f);

            RefreshQualityButtons();
            RefreshSettingsControls();
        }

        private Slider AddSliderRow(Transform parent, string title, float x, float y, float width, float min, float max,
            float value, bool whole, Action<float> onChanged, string format, out UiLabel valueLabel)
        {
            AddText("Label", parent, title, 20, UiTheme.Paper, UiAlign.Left, width - 220f, 28f, x, y);
            valueLabel = AddText("Value", parent, FormatSlider(value, format), 19, UiTheme.Yellow, UiAlign.Right,
                200f, 28f, x + width - 200f, y);
            UiLabel captured = valueLabel;
            Slider slider = UiFactory.MakeSlider(title, parent, min, max, value, whole, v =>
            {
                captured.Text = FormatSlider(v, format);
                if (onChanged != null) onChanged(v);
            });
            RectTransform rt = slider.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -(y + 34f));
            rt.sizeDelta = new Vector2(width, 26f);
            return slider;
        }

        private void RefreshSettingsControls()
        {
            if (_game == null || _game.Settings == null) return;
            GameSettings s = _game.Settings;

            if (_setMaster != null) _setMaster.SetValueWithoutNotify(s.masterVolume);
            if (_setMusic != null) _setMusic.SetValueWithoutNotify(s.musicVolume);
            if (_setSfx != null) _setSfx.SetValueWithoutNotify(s.sfxVolume);
            if (_setSensX != null) _setSensX.SetValueWithoutNotify(s.mouseSensitivity);
            if (_setSensY != null) _setSensY.SetValueWithoutNotify(s.verticalSensitivity);
            if (_setFov != null) _setFov.SetValueWithoutNotify(s.fieldOfView);
            if (_setMasterValue != null) _setMasterValue.Text = FormatSlider(s.masterVolume, "0%");
            if (_setMusicValue != null) _setMusicValue.Text = FormatSlider(s.musicVolume, "0%");
            if (_setSfxValue != null) _setSfxValue.Text = FormatSlider(s.sfxVolume, "0%");
            if (_setSensXValue != null) _setSensXValue.Text = FormatSlider(s.mouseSensitivity, "0.00");
            if (_setSensYValue != null) _setSensYValue.Text = FormatSlider(s.verticalSensitivity, "0.00");
            if (_setFovValue != null) _setFovValue.Text = FormatSlider(s.fieldOfView, "0");

            if (_setInvert != null) _setInvert.SetIsOnWithoutNotify(s.invertY);
            if (_setBob != null) _setBob.SetIsOnWithoutNotify(s.headBob);
            if (_setShowFps != null) _setShowFps.SetIsOnWithoutNotify(s.showFps);
            if (_setVsync != null) _setVsync.SetIsOnWithoutNotify(s.vsync);

            if (_setResolutionValue != null)
                _setResolutionValue.Text = s.resolutionWidth + " × " + s.resolutionHeight;
            if (_setFullscreenValue != null)
                _setFullscreenValue.Text = FullscreenName(s.fullscreenMode);
            if (_setFpsCapValue != null)
                _setFpsCapValue.Text = s.fpsLimit <= 0 ? "БЕЗ ОГРАНИЧЕНИЯ" : s.fpsLimit + " FPS";
        }

        private void CycleResolution(int direction)
        {
            if (_resolutionOptions.Count == 0)
            {
                _resolutionOptions.Add(new Vector2Int(1280, 720));
                _resolutionOptions.Add(new Vector2Int(1600, 900));
                _resolutionOptions.Add(new Vector2Int(1920, 1080));
                _resolutionOptions.Add(new Vector2Int(2560, 1440));
                _resolutionOptions.Add(new Vector2Int(3840, 2160));
            }

            GameSettings s = _game.Settings;
            Vector2Int current = new Vector2Int(s.resolutionWidth, s.resolutionHeight);
            int index = _resolutionOptions.IndexOf(current);
            if (index < 0)
            {
                _resolutionOptions.Insert(0, current);
                index = 0;
            }
            index = (index + direction + _resolutionOptions.Count) % _resolutionOptions.Count;
            s.resolutionWidth = _resolutionOptions[index].x;
            s.resolutionHeight = _resolutionOptions[index].y;
            _game.ApplySettings();
            RefreshSettingsControls();
        }

        private void CycleFullscreen()
        {
            _game.Settings.fullscreenMode = (_game.Settings.fullscreenMode + 1) % 3;
            _game.ApplySettings();
            RefreshSettingsControls();
        }

        private void CycleFpsCap()
        {
            int[] options = { 30, 60, 120, 0 };
            GameSettings s = _game.Settings;
            int index = 0;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == s.fpsLimit) { index = i; break; }
            }
            s.fpsLimit = options[(index + 1) % options.Length];
            _game.ApplySettings();
            RefreshSettingsControls();
        }

        private static string FullscreenName(int mode)
        {
            switch (mode)
            {
                case 0: return "ОКНО";
                case 2: return "ЭКСКЛЮЗИВНЫЙ ПОЛНЫЙ ЭКРАН";
                default: return "ПОЛНЫЙ ЭКРАН (БЕЗ РАМОК)";
            }
        }

        private static string FormatSlider(float value, string format)
        {
            if (format == "0%") return Mathf.RoundToInt(value * 100f) + "%";
            return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
        }

        private void RefreshQualityButtons()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_qualityButtons[i] == null) continue;
                _qualityButtons[i].color = _game.Settings.quality == i ? UiTheme.Yellow : UiTheme.PanelLight;
                UiLabel label = _qualityButtons[i].GetComponentInChildren<UiLabel>();
                if (label != null) label.Color = _game.Settings.quality == i ? UiTheme.Ink : UiTheme.Paper;
            }
        }

        // ------------------------------------------------------------------ armory

        private void BuildArmory()
        {
            _armory = ModalScreen("Armory", 1120f, 940f, out RectTransform content);
            AddText("Title", content, "АРСЕНАЛ", 44, UiTheme.Paper, UiAlign.Left, 500f, 56f, 42f, 24f).Bold = true;
            _armoryCurrency = AddText("Currency", content, "0 веритимани", 21, UiTheme.Yellow, UiAlign.Right, 420f, 30f, 640f, 36f);
            Button close = UiFactory.MakeButton("Close", content, "НАЗАД", CloseArmory, 22, false, 50f);
            Place(close.GetComponent<RectTransform>(), 920f, 30f, 160f, 50f);

            float y = 104f;
            for (int i = 0; i < GameContent.Weapons.Count; i++)
            {
                int slot = i;
                WeaponDefinition weapon = GameContent.Weapons[i];
                RectTransform row = TopLeft("Weapon" + i, content, 32f, y, 1056f, 68f);
                if (i % 2 == 1) UiFactory.MakePanel("RowBg", row, new Color(1f, 1f, 1f, 0.035f)).rectTransform.sizeDelta = new Vector2(1056f, 68f);
                UiLabel name = AddText("Name", row, (i + 1) + ". " + weapon.displayName, 22, UiTheme.Paper, UiAlign.Left, 560f, 28f, 16f, 8f);
                name.Bold = true;
                AddText("Stats", row, "Урон " + weapon.baseDamage.ToString("0.#") + "   •   Магазин " + weapon.magazine +
                    (weapon.pellets > 1 ? "   •   Дробь x" + weapon.pellets : "") + "   •   Скорострельность " + (1f / Mathf.Max(0.01f, weapon.fireInterval)).ToString("0.#") + "/с",
                    16, UiTheme.Muted, UiAlign.Left, 700f, 24f, 16f, 36f);
                _weaponStatus.Add(AddText("Status", row, "", 17, UiTheme.Yellow, UiAlign.Right, 240f, 26f, 540f, 8f));
                Button buyBtn = UiFactory.MakeButton("Buy", row, "", () => BuyWeapon(slot), 18, false, 42f);
                _weaponBuy.Add(buyBtn);
                Place(buyBtn.GetComponent<RectTransform>(), 880f, 13f, 160f, 42f);
                _weaponBuyLabels.Add(buyBtn.GetComponentInChildren<UiLabel>());
                y += 72f;
            }

            y += 8f;
            for (int i = 0; i < GameContent.Items.Count; i++)
            {
                int id = i;
                ItemDefinition item = GameContent.Items[i];
                RectTransform row = TopLeft("Item" + i, content, 32f, y, 1056f, 68f);
                if (i % 2 == 1) UiFactory.MakePanel("RowBg", row, new Color(1f, 1f, 1f, 0.035f)).rectTransform.sizeDelta = new Vector2(1056f, 68f);
                UiLabel name = AddText("Name", row, item.name, 22, UiTheme.Paper, UiAlign.Left, 560f, 28f, 16f, 8f);
                name.Bold = true;
                AddText("Desc", row, item.description, 15, UiTheme.Muted, UiAlign.Left, 700f, 26f, 16f, 36f);
                _itemStatus[i] = AddText("Status", row, "", 17, UiTheme.Yellow, UiAlign.Right, 240f, 26f, 540f, 8f);
                _itemBuy[i] = UiFactory.MakeButton("Buy", row, "", () => BuyItem(id), 18, false, 42f);
                Place(_itemBuy[i].GetComponent<RectTransform>(), 880f, 13f, 160f, 42f);
                _itemBuyLabels[i] = _itemBuy[i].GetComponentInChildren<UiLabel>();
                y += 72f;
            }

            AddText("Note", content, "Покупки сохраняются навсегда. Во время забега сначала тратятся заработанные веритимани.", 15, UiTheme.Muted, UiAlign.Left, 1040f, 28f, 42f, 892f);
            RefreshArmory();
        }

        private void BuyWeapon(int slot)
        {
            string message;
            if (_game.TryPurchaseWeapon(slot, out message))
            {
                Toast(message, 2.4f);
                RefreshArmory();
            }
            else
            {
                Toast(message, 2.4f);
            }
        }

        private void BuyItem(int id)
        {
            string message;
            if (_game.TryPurchaseItem(id, out message))
            {
                Toast(message, 2.4f);
                RefreshArmory();
            }
            else
            {
                Toast(message, 2.4f);
            }
        }

        public void RefreshArmory()
        {
            if (_armoryCurrency == null) return;
            _armoryCurrency.Text = FormatInt(_game.AvailableCurrency) + " веритимани";

            for (int i = 0; i < GameContent.Weapons.Count; i++)
            {
                WeaponDefinition weapon = GameContent.Weapons[i];
                bool owned = _game.Save.IsWeaponUnlocked(i);
                _weaponStatus[i].Text = owned ? "КУПЛЕНО" : weapon.price + " ВМ";
                _weaponStatus[i].Color = owned ? UiTheme.Heal : UiTheme.Yellow;
                _weaponBuy[i].interactable = !owned && _game.AvailableCurrency >= weapon.price;
                if (_weaponBuyLabels[i] != null) _weaponBuyLabels[i].Text = owned ? "ЕСТЬ" : "КУПИТЬ";
            }

            for (int i = 0; i < GameContent.Items.Count; i++)
            {
                ItemDefinition item = GameContent.Items[i];
                bool owned = _game.Save.IsItemUnlocked(i);
                _itemStatus[i].Text = owned ? "КУПЛЕНО" : item.price + " ВМ";
                _itemStatus[i].Color = owned ? UiTheme.Heal : UiTheme.Yellow;
                _itemBuy[i].interactable = !owned && _game.AvailableCurrency >= item.price;
                if (_itemBuyLabels[i] != null) _itemBuyLabels[i].Text = owned ? "ЕСТЬ" : "КУПИТЬ";
            }
        }

        private RectTransform ModalScreen(string name, float width, float height, out RectTransform content)
        {
            RectTransform screen = Screen(name);
            Image dim = UiFactory.MakePanel("Dim", screen, new Color(0f, 0f, 0f, 0.68f), UiFactory.WhiteSprite);
            RectTransform dr = dim.rectTransform;
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            Image panel = UiFactory.MakePanel("Window", screen, UiTheme.PanelLight);
            RectTransform pr = panel.rectTransform;
            pr.anchorMin = new Vector2(0.5f, 0.5f);
            pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(width, height);
            pr.anchoredPosition = Vector2.zero;
            content = pr;
            return screen;
        }

        // ------------------------------------------------------------------ end screens

        private void BuildGameOver()
        {
            _gameOver = Screen("GameOver");
            Image dim = UiFactory.MakePanel("Dim", _gameOver, new Color(0.08f, 0.01f, 0.01f, 0.72f), UiFactory.WhiteSprite);
            RectTransform dr = dim.rectTransform;
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            RectTransform panel = Center("Panel", _gameOver, 0f, 0f, 700f, 560f);
            UiFactory.MakePanel("Bg", panel, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(700f, 560f);
            UiLabel title = AddText("Title", panel, "ВЫ ПОГИБЛИ", 58, UiTheme.Danger, UiAlign.Center, 600f, 80f, 50f, 36f);
            title.Bold = true;
            AddText("Sub", panel, "Лес забрал ещё одного охотника", 20, UiTheme.Muted, UiAlign.Center, 600f, 30f, 50f, 116f);
            _gameOverStats = AddText("Stats", panel, "", 22, UiTheme.Paper, UiAlign.Center, 600f, 180f, 50f, 164f);
            Button retry = UiFactory.MakeButton("Retry", panel, "ПОПРОБОВАТЬ СНОВА", () => _game.RestartRun(), 26, true, 60f);
            Place(retry.GetComponent<RectTransform>(), 110f, 380f, 480f, 60f);
            Button menu = UiFactory.MakeButton("Menu", panel, "В ГЛАВНОЕ МЕНЮ", () => _game.ReturnToMenu(), 22, false, 50f);
            Place(menu.GetComponent<RectTransform>(), 110f, 452f, 480f, 50f);
        }

        private void BuildVictory()
        {
            _victory = Screen("Victory");
            Image dim = UiFactory.MakePanel("Dim", _victory, new Color(0.02f, 0.06f, 0.03f, 0.7f), UiFactory.WhiteSprite);
            RectTransform dr = dim.rectTransform;
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            RectTransform panel = Center("Panel", _victory, 0f, 0f, 760f, 620f);
            UiFactory.MakePanel("Bg", panel, UiTheme.Panel).rectTransform.sizeDelta = new Vector2(760f, 620f);
            UiLabel title = AddText("Title", panel, "ЛОРД ВЕРИТИ\nПОВЕРЖЕН", 50, UiTheme.Yellow, UiAlign.Center, 660f, 140f, 50f, 30f);
            title.Bold = true;
            AddText("Sub", panel, "Лес снова дышит спокойно. Жёлтые твари бегут прочь.", 19, UiTheme.Muted, UiAlign.Center, 660f, 30f, 50f, 166f);
            _victoryStats = AddText("Stats", panel, "", 22, UiTheme.Paper, UiAlign.Center, 660f, 190f, 50f, 214f);
            Button again = UiFactory.MakeButton("Again", panel, "ИГРАТЬ СНОВА", () => _game.RestartRun(), 26, true, 60f);
            Place(again.GetComponent<RectTransform>(), 140f, 430f, 480f, 60f);
            Button menu = UiFactory.MakeButton("Menu", panel, "В ГЛАВНОЕ МЕНЮ", () => _game.ReturnToMenu(), 22, false, 50f);
            Place(menu.GetComponent<RectTransform>(), 140f, 502f, 480f, 50f);
        }

        // ------------------------------------------------------------------ public API

        public void ShowMainMenu()
        {
            HideAll();
            _menu.gameObject.SetActive(true);
            RefreshMenuStats();
        }

        public void ShowHud()
        {
            HideAll();
            _hud.gameObject.SetActive(true);
            _lastHealth = -1;
            _lastAmmo = -1;
            _lastWeapon = -1;
            _lastKills = -1;
            _lastScore = -1;
            _lastCurrency = -1;
            _lastBossHp = -1;
        }

        public void ShowPause()
        {
            _pause.gameObject.SetActive(true);
            RefreshPauseStats();
        }

        public void ResumeHud()
        {
            if (_settings != null) _settings.gameObject.SetActive(false);
            if (_armory != null) _armory.gameObject.SetActive(false);
            if (_pause != null) _pause.gameObject.SetActive(false);
        }

        public void ShowGameOver()
        {
            HideAll();
            _gameOver.gameObject.SetActive(true);
            _gameOverStats.Text = BuildRunStats();
        }

        public void ShowVictory()
        {
            HideAll();
            _victory.gameObject.SetActive(true);
            _victoryStats.Text = BuildRunStats();
        }

        public void BindPlayer(PlayerController player)
        {
            if (_boundHealth != null) _boundHealth.Damaged -= OnPlayerDamaged;
            _boundPlayer = player;
            _boundHealth = player != null ? player.Health : null;
            if (_boundHealth != null) _boundHealth.Damaged += OnPlayerDamaged;
        }

        public void Toast(string message, float duration = 3.2f)
        {
            if (string.IsNullOrEmpty(message)) return;
            _toastText.Text = message;
            _toastPanel.gameObject.SetActive(true);
            _toastGroup.alpha = 1f;
            _toastTimer = Mathf.Max(0.6f, duration);
            _toastDuration = _toastTimer;
        }

        public void OpenArmoryFromMenu()
        {
            _browsingArmoryFromPause = false;
            RefreshArmory();
            _armory.gameObject.SetActive(true);
        }

        public void OpenArmoryFromPause()
        {
            _browsingArmoryFromPause = true;
            RefreshArmory();
            _armory.gameObject.SetActive(true);
        }

        public void OpenSettingsFromMenu()
        {
            _settingsFromPause = false;
            RefreshSettingsControls();
            RefreshQualityButtons();
            _settings.gameObject.SetActive(true);
        }

        public void OpenSettingsFromPause()
        {
            _settingsFromPause = true;
            RefreshSettingsControls();
            RefreshQualityButtons();
            _settings.gameObject.SetActive(true);
        }

        public void CloseSettings()
        {
            _settings.gameObject.SetActive(false);
            if (_settingsFromPause) RefreshPauseStats();
        }

        public void OpenDeveloperGitHub()
        {
            Application.OpenURL("https://github.com/Hero3959");
        }

        public void CloseArmory()
        {
            _armory.gameObject.SetActive(false);
            if (_browsingArmoryFromPause) RefreshPauseStats();
            else RefreshMenuStats();
        }

        public void RefreshMenuStats()
        {
            if (_menuStats == null) return;
            _menuStats.Text = "ЛУЧШИЙ СЧЁТ: " + FormatInt(_game.Save.bestScore) +
                              "\nВЕРИТИМАНИ: " + FormatInt(_game.Save.veritymani) +
                              "\nЗАБЕГОВ: " + _game.Save.runs +
                              (_game.Save.bossDefeated ? "\nЛОРД ВЕРИТИ ПОВЕРЖЕН" : "");
            RefreshArmory();
        }

        private void RefreshPauseStats()
        {
            if (_pauseStats == null) return;
            _pauseStats.Text = "Убито: " + _game.Session.Kills + " / " + GameSession.KillsToBoss +
                               "   •   Счёт: " + FormatInt(_game.Session.Score) +
                               "   •   Веритимани: " + FormatInt(_game.AvailableCurrency);
        }

        private string BuildRunStats()
        {
            GameSession s = _game.Session;
            return "СЧЁТ: " + FormatInt(s.Score) +
                   "\nУБИТО ВЕРИТИ: " + s.Kills + "   •   МИНИ: " + s.MiniKills +
                   "\nВРЕМЯ: " + FormatTime(s.RunTime) +
                   "\nЗАРАБОТАНО: " + FormatInt(s.RunVeritymani) + " веритимани" +
                   "\nЛУЧШИЙ СЧЁТ: " + FormatInt(_game.Save.bestScore);
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(_toastTimer / 0.45f);
                _toastGroup.alpha = Mathf.Min(1f, fade);
                if (_toastTimer <= 0f)
                {
                    _toastPanel.gameObject.SetActive(false);
                    _toastGroup.alpha = 0f;
                }
            }

            if (_damageFlash > 0f)
            {
                _damageFlash = Mathf.Max(0f, _damageFlash - Time.unscaledDeltaTime * 1.6f);
                _damageVignette.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_damageFlash) * 0.85f);
            }

            if (_hitFlash > 0f)
            {
                _hitFlash = Mathf.Max(0f, _hitFlash - Time.unscaledDeltaTime * 5.5f);
                for (int i = 0; i < _hitLines.Length; i++)
                {
                    Color c = _hitLines[i].color;
                    c.a = Mathf.Clamp01(_hitFlash);
                    _hitLines[i].color = c;
                }
            }

            if (!_hud.gameObject.activeSelf || _game == null) return;

            RefreshHud();

            if (_game.Settings.showFps)
            {
                _fpsTimer -= Time.unscaledDeltaTime;
                if (_fpsTimer <= 0f)
                {
                    _fpsTimer = 0.35f;
                    _fpsText.Text = Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)) + " FPS";
                    _fpsText.Enabled = true;
                }
            }
            else
            {
                _fpsText.Enabled = false;
            }
        }

        private void RefreshHud()
        {
            PlayerController player = _game.Player;
            GameSession session = _game.Session;
            if (player == null || session == null) return;

            PlayerHealth health = player.Health;
            if (health != null)
            {
                int hp = Mathf.CeilToInt(health.Health);
                if (hp != _lastHealth)
                {
                    _lastHealth = hp;
                    _healthText.Text = hp.ToString();
                    _healthFill.fillAmount = Mathf.Clamp01(health.Health / PlayerHealth.MaxHealth);
                    _healthFill.color = health.Health <= 30f ? UiTheme.Danger : UiTheme.Leaf;
                }
            }

            PlayerWeapons weapons = player.Weapons;
            if (weapons != null)
            {
                int ammo = weapons.CurrentAmmo;
                int slot = weapons.CurrentSlot;
                if (ammo != _lastAmmo || slot != _lastWeapon || _weaponText.Text.Length == 0)
                {
                    _lastAmmo = ammo;
                    _lastWeapon = slot;
                    WeaponDefinition def = weapons.CurrentDefinition;
                    _weaponText.Text = def != null ? def.displayName.ToUpperInvariant() : "";
                    _ammoText.Text = weapons.IsReloading ? "ПЕРЕЗАРЯДКА" : ammo + " / ∞";
                }
                for (int i = 0; i < 6; i++)
                {
                    bool unlocked = weapons.IsSlotUnlocked(i);
                    bool current = slot == i;
                    Image img = _slotImages[i];
                    img.color = current ? new Color(0.98f, 0.8f, 0.12f, 0.92f)
                        : unlocked ? new Color(0.1f, 0.16f, 0.11f, 0.8f)
                        : new Color(0.05f, 0.07f, 0.06f, 0.55f);
                    _slotLabels[i].Color = current ? UiTheme.Ink : (unlocked ? UiTheme.Paper : UiTheme.Muted);
                }
            }

            if (session.Kills != _lastKills)
            {
                _lastKills = session.Kills;
                _objectiveBody.Text = BuildObjective(session);
            }

            if (_game.Director != null)
            {
                _waveText.Text = "ВОЛНА " + _game.Director.Wave;
                _waveRemainingText.Text = "ОСТАЛОСЬ: " + Mathf.Max(0, _game.Director.WaveTotal - _game.Director.WaveKills);
            }
            if (session.Score != _lastScore)
            {
                _lastScore = session.Score;
                _scoreText.Text = FormatInt(session.Score);
                _timerText.Text = FormatTime(session.RunTime);
            }
            else
            {
                _timerText.Text = FormatTime(session.RunTime);
            }
            if (session.DisplayedCurrency != _lastCurrency)
            {
                _lastCurrency = session.DisplayedCurrency;
                _currencyText.Text = FormatInt(session.DisplayedCurrency) + " ВМ";
            }

            if (_promptPanel != null)
            {
                IInteractable interactable = player.Interactor != null ? player.Interactor.Current : null;
                bool show = interactable != null && _game.State == GameState.Playing;
                _promptPanel.gameObject.SetActive(show);
                if (show) _promptText.Text = "E   " + interactable.Prompt;
            }

            LordVerityBoss boss = _game.Boss;
            bool bossActive = boss != null && boss.IsAlive;
            _bossPanel.gameObject.SetActive(bossActive);
            if (bossActive)
            {
                int hp = Mathf.CeilToInt(boss.Health);
                if (hp != _lastBossHp)
                {
                    _lastBossHp = hp;
                    _bossFill.fillAmount = boss.HealthFraction;
                }
            }

            if (_game.Settings.showFps && _fpsTimer <= 0f) _fpsText.Enabled = true;
        }

        private string BuildObjective(GameSession session)
        {
            if (session.BossDefeated) return "Лорд Верити повержен. Лес свободен.";
            if (_game.Boss != null && _game.Boss.IsAlive) return "Убейте Лорда Верити!";
            if (session.BossUnlocked) return "Алтарь пробудился.\nИдите к алтарю в восточном лесу.";
            return "Уничтожьте жёлтых верити.\nПрогресс: " + session.Kills + " / " + GameSession.KillsToBoss +
                   "\nОсталось: " + session.KillsRemainingForBoss;
        }

        private void OnPlayerDamaged(float amount)
        {
            _damageFlash = 1f;
        }

        private void OnHitConfirmed()
        {
            _hitFlash = 1f;
        }

        private void OnDestroy()
        {
            if (_boundHealth != null) _boundHealth.Damaged -= OnPlayerDamaged;
            VFXManager.HitConfirmed -= OnHitConfirmed;
        }

        public static string FormatInt(int value)
        {
            return value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ").Replace("\u00A0", " ");
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
