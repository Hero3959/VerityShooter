using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VerityShooter.UI
{
    public enum UiAlign
    {
        Left,
        Center,
        Right
    }

    /// <summary>
    /// Thin wrapper around TextMeshPro (preferred) with a legacy uGUI Text fallback.
    /// The fallback keeps the game readable even when TMP essential resources have not
    /// been imported into a fresh project yet.
    /// </summary>
    public class UiLabel : MonoBehaviour
    {
        public TextMeshProUGUI Tmp { get; private set; }
        public Text Legacy { get; private set; }
        public RectTransform Rect { get; private set; }

        private int _fontSize;
        private bool _bold;
        private UiAlign _align = UiAlign.Left;

        public void Attach(TextMeshProUGUI tmp, Text legacy, int fontSize)
        {
            Tmp = tmp;
            Legacy = legacy;
            Rect = (RectTransform)transform;
            _fontSize = fontSize;
            ApplyAll();
        }

        public string Text
        {
            get
            {
                if (Tmp != null) return Tmp.text;
                if (Legacy != null) return Legacy.text;
                return string.Empty;
            }
            set
            {
                if (Tmp != null) Tmp.text = value ?? string.Empty;
                if (Legacy != null) Legacy.text = value ?? string.Empty;
            }
        }

        public Color Color
        {
            get
            {
                if (Tmp != null) return Tmp.color;
                if (Legacy != null) return Legacy.color;
                return Color.white;
            }
            set
            {
                if (Tmp != null) Tmp.color = value;
                if (Legacy != null) Legacy.color = value;
            }
        }

        public float FontSize
        {
            get { return _fontSize; }
            set
            {
                _fontSize = Mathf.Max(6, Mathf.RoundToInt(value));
                if (Tmp != null) Tmp.fontSize = _fontSize;
                if (Legacy != null) Legacy.fontSize = _fontSize;
            }
        }

        public bool Bold
        {
            get { return _bold; }
            set
            {
                _bold = value;
                ApplyBold();
            }
        }

        public UiAlign Align
        {
            get { return _align; }
            set
            {
                _align = value;
                ApplyAlign();
            }
        }

        public bool Enabled
        {
            get { return gameObject.activeSelf; }
            set { gameObject.SetActive(value); }
        }

        private void ApplyAll()
        {
            FontSize = _fontSize;
            ApplyAlign();
            ApplyBold();
        }

        private void ApplyAlign()
        {
            if (Tmp != null)
            {
                switch (_align)
                {
                    case UiAlign.Center: Tmp.alignment = TextAlignmentOptions.Center; break;
                    case UiAlign.Right: Tmp.alignment = TextAlignmentOptions.MidlineRight; break;
                    default: Tmp.alignment = TextAlignmentOptions.MidlineLeft; break;
                }
            }
            if (Legacy != null)
            {
                switch (_align)
                {
                    case UiAlign.Center: Legacy.alignment = TextAnchor.MiddleCenter; break;
                    case UiAlign.Right: Legacy.alignment = TextAnchor.MiddleRight; break;
                    default: Legacy.alignment = TextAnchor.MiddleLeft; break;
                }
            }
        }

        private void ApplyBold()
        {
            if (Tmp != null) Tmp.fontStyle = _bold ? FontStyles.Bold : FontStyles.Normal;
            if (Legacy != null) Legacy.fontStyle = _bold ? FontStyle.Bold : FontStyle.Normal;
        }
    }
}
