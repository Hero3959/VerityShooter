using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VerityShooter.Audio;
using VerityShooter.Utils;

namespace VerityShooter.UI
{
    /// <summary>Small helpers that build runtime uGUI hierarchies without prefabs.</summary>
    public static class UiFactory
    {
        public static Sprite WhiteSprite { get; private set; }
        public static Sprite RoundSprite { get; private set; }
        public static Font LegacyFont { get; private set; }
        public static TMP_FontAsset FontAsset { get; private set; }

        private static bool _initialised;

        public static void EnsureInitialised()
        {
            if (WhiteSprite == null)
            {
                Texture2D white = Texture2D.whiteTexture;
                WhiteSprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (RoundSprite == null) RoundSprite = TextureFactory.RoundedSprite(14, 64);
            if (_initialised) return;
            _initialised = true;

            LegacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (LegacyFont == null)
            {
                try
                {
                    LegacyFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Verdana" }, 24);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[VerityShooter] No UI font available: " + e.Message);
                }
            }

            try
            {
                if (LegacyFont != null && Shader.Find("TextMeshPro/Distance Field") != null)
                {
                    FontAsset = TMP_FontAsset.CreateFontAsset(LegacyFont);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[VerityShooter] TextMeshPro font creation failed, using legacy text: " + e.Message);
                FontAsset = null;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            EnsureInitialised();
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(200f, 50f);
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            RectTransform rt = Rect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image MakePanel(string name, Transform parent, Color color, Sprite sprite = null)
        {
            RectTransform rt = Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite != null ? sprite : RoundSprite;
            image.type = image.sprite == RoundSprite ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static UiLabel MakeLabel(string name, Transform parent, string text, int size, Color color, UiAlign align = UiAlign.Left, bool bold = false)
        {
            EnsureInitialised();
            RectTransform rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(300f, size + 12f);

            TextMeshProUGUI tmp = null;
            Text legacy = null;
            if (FontAsset != null)
            {
                tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
                tmp.font = FontAsset;
                tmp.fontSize = size;
                tmp.color = color;
                tmp.raycastTarget = false;
                tmp.richText = true;
                tmp.text = text;
                if (bold) tmp.fontStyle = FontStyles.Bold;
                switch (align)
                {
                    case UiAlign.Center: tmp.alignment = TextAlignmentOptions.Center; break;
                    case UiAlign.Right: tmp.alignment = TextAlignmentOptions.MidlineRight; break;
                    default: tmp.alignment = TextAlignmentOptions.MidlineLeft; break;
                }
            }
            else
            {
                legacy = rt.gameObject.AddComponent<Text>();
                legacy.font = LegacyFont;
                legacy.fontSize = size;
                legacy.color = color;
                legacy.raycastTarget = false;
                legacy.supportRichText = true;
                legacy.text = text;
                legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
                legacy.verticalOverflow = VerticalWrapMode.Overflow;
                if (bold) legacy.fontStyle = FontStyle.Bold;
                switch (align)
                {
                    case UiAlign.Center: legacy.alignment = TextAnchor.MiddleCenter; break;
                    case UiAlign.Right: legacy.alignment = TextAnchor.MiddleRight; break;
                    default: legacy.alignment = TextAnchor.MiddleLeft; break;
                }
            }

            UiLabel label = rt.gameObject.AddComponent<UiLabel>();
            label.Attach(tmp, legacy, size);
            label.Bold = bold;
            return label;
        }

        public static Button MakeButton(string name, Transform parent, string text, UnityAction onClick, int fontSize = 28,
            bool accent = false, float height = 58f)
        {
            Color bg = accent ? UiTheme.Yellow : UiTheme.PanelLight;
            Color fg = accent ? UiTheme.Ink : UiTheme.Paper;
            Image image = MakePanel(name, parent, bg);
            image.raycastTarget = true;
            image.rectTransform.sizeDelta = new Vector2(340f, height);

            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            RectTransform labelRect = Stretch("Label", image.transform, 18f, 18f, 4f, 4f);
            UiLabel label = MakeLabel("Text", labelRect, text, fontSize, fg, UiAlign.Center, true);
            RectTransform textRect = label.Rect;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUi();
            });
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        public static Slider MakeSlider(string name, Transform parent, float min, float max, float value, bool wholeNumbers,
            UnityAction<float> onChanged)
        {
            RectTransform root = Rect(name, parent);
            root.sizeDelta = new Vector2(420f, 26f);

            Image background = MakePanel("Background", root, new Color(0.05f, 0.07f, 0.06f, 0.9f));
            background.raycastTarget = true;
            RectTransform bg = background.rectTransform;
            bg.anchorMin = new Vector2(0f, 0.5f);
            bg.anchorMax = new Vector2(1f, 0.5f);
            bg.sizeDelta = new Vector2(0f, 10f);
            bg.anchoredPosition = Vector2.zero;

            RectTransform fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-18f, 10f);
            fillArea.anchoredPosition = Vector2.zero;
            Image fill = MakePanel("Fill", fillArea, UiTheme.Yellow);
            fill.raycastTarget = true;
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(1f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            RectTransform handleArea = Rect("Handle Slide Area", root);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(9f, 0f);
            handleArea.offsetMax = new Vector2(-9f, 0f);
            Image handle = MakePanel("Handle", handleArea, UiTheme.Paper, TextureFactory.CircleSprite(32));
            handle.rectTransform.sizeDelta = new Vector2(24f, 24f);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.value = Mathf.Clamp(value, min, max);
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        public static Toggle MakeToggle(string name, Transform parent, string text, bool value, UnityAction<bool> onChanged)
        {
            RectTransform root = Rect(name, parent);
            root.sizeDelta = new Vector2(420f, 38f);

            Image box = MakePanel("Box", root, new Color(0.05f, 0.07f, 0.06f, 0.9f));
            RectTransform boxRect = box.rectTransform;
            boxRect.anchorMin = new Vector2(0f, 0.5f);
            boxRect.anchorMax = new Vector2(0f, 0.5f);
            boxRect.pivot = new Vector2(0f, 0.5f);
            boxRect.sizeDelta = new Vector2(28f, 28f);
            boxRect.anchoredPosition = Vector2.zero;
            box.raycastTarget = true;

            Image check = MakePanel("Check", box.transform, UiTheme.Yellow, TextureFactory.CircleSprite(24));
            check.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            check.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            check.rectTransform.sizeDelta = new Vector2(18f, 18f);

            UiLabel label = MakeLabel("Text", root, text, 24, UiTheme.Paper);
            RectTransform lr = label.Rect;
            lr.anchorMin = new Vector2(0f, 0f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.offsetMin = new Vector2(42f, 0f);
            lr.offsetMax = Vector2.zero;

            Toggle toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = value;
            if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);
            toggle.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.PlayUi(); });
            return toggle;
        }

        public static Image MakeBar(string name, Transform parent, Color back, Color fill, out Image fillImage)
        {
            Image bg = MakePanel(name, parent, back);
            fillImage = MakePanel("Fill", bg.transform, fill);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            fillImage.fillAmount = 1f;
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
            return bg;
        }

        public static CanvasGroup Group(GameObject go, float alpha)
        {
            CanvasGroup group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            group.alpha = alpha;
            return group;
        }
    }
}
