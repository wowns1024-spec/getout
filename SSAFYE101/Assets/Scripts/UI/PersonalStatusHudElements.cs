using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    internal static class PersonalStatusHudElements
    {
        internal static RectTransform Rect(string name, Transform parent, float x = 0, float y = 0, float w = 0, float h = 0)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            Place(r, x, y, w, h); return r;
        }
        internal static void Place(RectTransform r, float x, float y, float w, float h)
        { r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
        internal static void Stretch(RectTransform r)
        { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        internal static Image Panel(RectTransform r, Color color)
        {
            var g = r.gameObject.AddComponent<Image>(); g.raycastTarget = false;
            g.sprite = Resources.Load<Sprite>(LobbyUiResources.PanelResourcePath); g.type = Image.Type.Sliced; g.color = color; return g;
        }
        internal static RawImage Icon(string name, Transform parent, string resource)
        {
            var g = Rect(name, parent).gameObject.AddComponent<RawImage>(); g.raycastTarget = false;
            g.texture = LobbyUiResources.LoadUiIcon(resource); return g;
        }
        internal static TMP_Text Label(string name, Transform parent, int size, LobbyUiTokens.FontFace face)
        {
            var t = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = LobbyUiResources.LoadFont(face); t.fontSize = size; t.richText = false; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis;
            t.alignment = TextAlignmentOptions.MidlineLeft; t.color = LobbyUiTokens.WarmIvory; return t;
        }
    }
}
