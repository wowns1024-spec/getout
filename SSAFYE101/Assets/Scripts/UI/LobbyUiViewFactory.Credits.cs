using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.LobbyUiTokens;

namespace GetOut.UI
{
    internal static partial class LobbyUiViewFactory
    {
        internal static LobbyCreditsPanel BuildCredits(RectTransform parent)
        {
            var view = new LobbyCreditsPanel();
            var overlay = Panel(parent, "Overlay_Credits", FullRect(), WithAlpha(InkNavy, 0.96f), true);
            view.Root = overlay.gameObject;
            var panel = Panel(overlay, "Panel_Credits", new Rect(0, 0, 1280, 900), InkNavy, true);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;

            TMP_Text Label(string name, string key, Rect rect, TypeStyle style)
            {
                var label = Text(null, panel, name, "", rect, style, WarmIvory, TextAlignmentOptions.MidlineLeft);
                view.Labels.Add((label, key));
                return label;
            }
            Button Action(string name, string key, Rect rect)
            {
                var button = Button(null, panel, name, "", rect, ButtonKind.Secondary, out var label);
                view.Labels.Add((label, key));
                // 방향키 자동 탐색이 오버레이 밖의 로비 버튼으로 나가지 않게 한다. Tab 순서는 패널이 관리한다.
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                return button;
            }

            Label("Title", "credits.title", new Rect(32, 16, 780, 64), HeadingM);
            view.Close = Action("Button_CloseCredits", "credits.close", new Rect(1048, 24, 200, 56));
            view.Models = Action("Button_Models", "credits.models", new Rect(32, 100, 260, 56));
            view.Licenses = Action("Button_Licenses", "credits.licenses", new Rect(308, 100, 260, 56));
            view.Previous = Action("Button_Previous", "credits.previous", new Rect(840, 100, 196, 56));
            view.Next = Action("Button_Next", "credits.next", new Rect(1052, 100, 196, 56));
            view.DocumentTitle = Label("DocumentTitle", "credits.models", new Rect(32, 174, 1216, 36), LabelL);
            view.Labels.RemoveAt(view.Labels.Count - 1);

            var viewport = Panel(panel, "DocumentViewport", new Rect(32, 228, 1180, 540), WarmIvory, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            view.Body = Text(null, viewport, "Document", "",
                new Rect(18, 0, 1144, 540), BodyM, InkNavy, TextAlignmentOptions.TopLeft);
            view.Body.margin = new Vector4(0, 16, 0, 16);
            view.Body.richText = false;
            view.Scroll = viewport.gameObject.AddComponent<ScrollRect>();
            view.Scroll.viewport = viewport;
            view.Scroll.content = view.Body.rectTransform;
            view.Scroll.horizontal = false;
            view.Scroll.vertical = true;
            view.Scroll.movementType = ScrollRect.MovementType.Clamped;
            view.Scroll.scrollSensitivity = 48;
            var track = Panel(panel, "ScrollTrack", new Rect(1224, 228, 24, 540), DisabledBorder, true);
            var handle = Panel(track, "Handle", new Rect(0, 0, 24, 72), PlayfulYellow, true);
            Stretch(handle);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            view.Scroll.verticalScrollbar = scrollbar;
            view.Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            view.Status = Label("Status", "credits.hint", new Rect(32, 782, 1216, 36), BodyM);
            view.Labels.RemoveAt(view.Labels.Count - 1);
            view.Copy = Action("Button_CopyDocument", "credits.copy", new Rect(32, 832, 260, 56));
            view.Retry = Action("Button_RetryDocument", "credits.retry", new Rect(308, 832, 260, 56));
            view.Wire();
            view.Root.SetActive(false);
            return view;
        }
    }
}
