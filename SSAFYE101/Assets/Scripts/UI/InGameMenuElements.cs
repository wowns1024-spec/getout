using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    internal static class InGameMenuElements
    {
        internal static TMP_Text Text(string name, Transform parent, int size, LobbyUiTokens.FontFace face, Color color, float lineHeight)
        {
            var label = Label(name, parent, size, face); label.color = color;
            var info = label.font.faceInfo;
            float scale = size / info.pointSize * info.scale;
            label.lineSpacing = (lineHeight - info.lineHeight * scale) / (size * .01f);
            return label;
        }
        internal static Button Action(string name, Transform parent, UnityAction callback, bool primary = false, bool danger = false)
        {
            var root = Rect(name, parent, 0, 0, 376, 56);
            var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var button = root.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None;
            var visual = Rect(name + "Visual", root); Stretch(visual);
            var fill = Panel(visual, danger ? LobbyUiTokens.Error : primary ? LobbyUiTokens.InkNavy : LobbyUiTokens.WarmIvory);
            button.targetGraphic = fill;
            var outline = visual.gameObject.AddComponent<Outline>(); outline.effectColor = LobbyUiTokens.InkNavy;
            outline.effectDistance = new Vector2(1, -1); outline.enabled = !primary && !danger;
            var label = Text(name + "Label", visual, 22, LobbyUiTokens.FontFace.NotoMedium,
                primary && !danger ? LobbyUiTokens.WarmIvory : LobbyUiTokens.InkNavy, 28);
            Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(24, 0); label.rectTransform.offsetMax = new Vector2(-24, 0);
            label.alignment = TextAlignmentOptions.Midline;
            var focus = Rect(name + "Focus", root); Stretch(focus); focus.offsetMin = new Vector2(-6, -6); focus.offsetMax = new Vector2(6, 6);
            var focusGroup = focus.gameObject.AddComponent<Image>(); focusGroup.color = Color.clear; focusGroup.raycastTarget = false;
            if (!danger) Frame("Support", focus, LobbyUiTokens.InkNavy, 4);
            Frame("Ring", focus, danger ? LobbyUiTokens.InkNavy : LobbyUiTokens.PlayfulYellow, 2);
            RawImage arrow = null;
            if (!danger)
            {
                arrow = Icon(name + "Hover", visual, "button-hover-arrow"); Place(arrow.rectTransform, 6, -22, 12, 12);
            }
            root.gameObject.AddComponent<LobbyUiButtonFeedback>().Configure(visual, focusGroup, arrow, button, label, outline);
            UiSfxButtonHook.Attach(button);
            button.onClick.AddListener(callback); return button;
        }
        private static void Frame(string name, Transform parent, Color color, float thickness)
        {
            var r = Rect(name, parent); Stretch(r);
            var graphic = r.gameObject.AddComponent<InGameMenuFrameGraphic>(); graphic.color = color; graphic.Thickness = thickness; graphic.raycastTarget = false;
        }
        internal static TMP_Text ButtonLabel(Button button) => button.GetComponentInChildren<TMP_Text>(true);
        internal static void Cycle(params Selectable[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                var previous = controls[(i + controls.Length - 1) % controls.Length]; var next = controls[(i + 1) % controls.Length];
                controls[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous, selectOnLeft = previous, selectOnDown = next, selectOnRight = next };
            }
        }
    }
}
