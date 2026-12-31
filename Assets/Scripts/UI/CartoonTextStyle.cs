using TMPro;
using UnityEngine;

namespace Adventurer2D
{
    public static class CartoonTextStyle
    {
        public static TMP_FontAsset HeadingFont;
        public static TMP_FontAsset BodyFont;

        public static void ApplyAllInScene()
        {
            foreach (var tmp in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = tmp.gameObject.name;
                bool isHeading = n.StartsWith("L_") || n.Contains("Title") || n.Contains("BossPhase") || n.Contains("RetryTitle") || n.Contains("PauseTitle") || n.Contains("VicTitle");
                Apply(tmp, isHeading);
            }
        }

        public static void Apply(TextMeshProUGUI tmp, bool isHeading = false)
        {
            if (tmp == null) return;
            TMP_FontAsset targetFont = isHeading ? (HeadingFont != null ? HeadingFont : BodyFont) : (BodyFont != null ? BodyFont : HeadingFont);
            if (targetFont != null)
            {
                tmp.font = targetFont;
            }

            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(20, 20, 35, 255);

            var mat = tmp.fontMaterial;
            if (mat != null)
            {
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.75f));
                mat.SetFloat("_UnderlayOffsetX", 0.35f);
                mat.SetFloat("_UnderlayOffsetY", -0.35f);
                mat.SetFloat("_UnderlaySoftness", 0.15f);
            }
        }
    }
}
