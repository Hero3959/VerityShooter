using UnityEngine;

namespace VerityShooter.UI
{
    /// <summary>Shared palette for all runtime UI. Bright forest colours with Verity yellow accents.</summary>
    public static class UiTheme
    {
        public static readonly Color Ink = new Color(0.09f, 0.12f, 0.1f, 1f);
        public static readonly Color InkSoft = new Color(0.15f, 0.2f, 0.16f, 1f);
        public static readonly Color Paper = new Color(0.96f, 0.95f, 0.86f, 1f);
        public static readonly Color Yellow = new Color(1f, 0.82f, 0.11f, 1f);
        public static readonly Color YellowDeep = new Color(0.93f, 0.64f, 0.05f, 1f);
        public static readonly Color Leaf = new Color(0.34f, 0.68f, 0.28f, 1f);
        public static readonly Color LeafDark = new Color(0.12f, 0.28f, 0.16f, 1f);
        public static readonly Color Sky = new Color(0.55f, 0.78f, 0.93f, 1f);
        public static readonly Color Danger = new Color(0.9f, 0.25f, 0.2f, 1f);
        public static readonly Color Heal = new Color(0.38f, 0.9f, 0.48f, 1f);
        public static readonly Color Purple = new Color(0.66f, 0.38f, 0.98f, 1f);

        public static readonly Color Panel = new Color(0.07f, 0.1f, 0.08f, 0.86f);
        public static readonly Color PanelLight = new Color(0.13f, 0.18f, 0.14f, 0.92f);
        public static readonly Color PanelHover = new Color(0.2f, 0.27f, 0.2f, 0.95f);
        public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.35f);
        public static readonly Color Muted = new Color(0.7f, 0.74f, 0.66f, 1f);

        public static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.white;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
