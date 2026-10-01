using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>로비 캔버스 안의 문서 열람기. EventSystem과 게임 입력 포커스의 소유권은 로비에 둔다.</summary>
    internal sealed class LobbyCreditsPanel
    {
        internal GameObject Root;
        internal TMP_Text Body, DocumentTitle, Status;
        internal ScrollRect Scroll;
        internal Button Models, Licenses, Previous, Next, Copy, Retry, Close;
        internal readonly List<(TMP_Text Label, string Key)> Labels = new();
        internal event Action CloseRequested;
        private bool _korean;
        private int _index = -1;
        private bool _loaded;
        private bool _copied;
        private string _document;
        internal bool IsOpen => Root != null && Root.activeSelf;

        internal void Wire()
        {
            Models.onClick.AddListener(() => ShowDocument(-1));
            Licenses.onClick.AddListener(() => ShowDocument(0));
            Previous.onClick.AddListener(() => ShowDocument(Math.Max(0, _index - 1)));
            Next.onClick.AddListener(() => ShowDocument(Math.Min(CreditsDocuments.Count - 1, _index + 1)));
            Retry.onClick.AddListener(() => ShowDocument(_index));
            Copy.onClick.AddListener(() =>
            {
                if (!_loaded) return;
                GUIUtility.systemCopyBuffer = _document;
                _copied = true;
                Status.text = CreditsDocuments.Text("credits.copied", _korean);
            });
            Close.onClick.AddListener(() => CloseRequested?.Invoke());
        }

        internal void Open(bool korean)
        {
            Root.SetActive(true);
            Root.transform.SetAsLastSibling();
            SetLanguage(korean);
            ShowDocument(-1);
            EventSystem.current?.SetSelectedGameObject(Close.gameObject);
        }

        internal void Hide()
        {
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(Root.transform))
                events.SetSelectedGameObject(null);
            Root.SetActive(false);
        }

        internal void SetLanguage(bool korean)
        {
            _korean = korean;
            foreach (var item in Labels) item.Label.text = CreditsDocuments.Text(item.Key, korean);
            if (IsOpen) RefreshText();
        }

        private void ShowDocument(int index)
        {
            _index = index;
            _copied = false;
            _loaded = CreditsDocuments.TryRead(index, out _document);
            Previous.interactable = index > 0;
            Next.interactable = index >= 0 && index < CreditsDocuments.Count - 1;
            Copy.interactable = _loaded;
            Retry.gameObject.SetActive(!_loaded);
            RefreshText();
            Scroll.StopMovement();
            Scroll.verticalNormalizedPosition = 1;
            // 끝 페이지/재시도 성공으로 선택 버튼이 비활성화되어도 키보드 포커스를 잃지 않는다.
            var selected = EventSystem.current?.currentSelectedGameObject;
            var selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            if (selectable != null && (!selectable.IsActive() || !selectable.IsInteractable()))
                EventSystem.current.SetSelectedGameObject(Close.gameObject);
        }

        private void RefreshText()
        {
            DocumentTitle.text = _index < 0 ? CreditsDocuments.Text("credits.models", _korean) :
                $"{_index + 1} / {CreditsDocuments.Count}   {CreditsDocuments.FileName(_index)}";
            Status.text = CreditsDocuments.Text(_copied ? "credits.copied" : "credits.hint", _korean);
            Body.text = _loaded ? _document : CreditsDocuments.Text("credits.error", _korean);
            // 긴 Apache 전문도 한 개의 스크롤 콘텐츠로 배치한다. 원문을 TMP 태그로 해석하지 않는다.
            Canvas.ForceUpdateCanvases();
            float height = Body.GetPreferredValues(Body.text, Body.rectTransform.rect.width, Mathf.Infinity).y;
            Body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Math.Max(height + 32, Scroll.viewport.rect.height));
            Scroll.Rebuild(CanvasUpdate.PostLayout);
        }

        internal void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { CloseRequested?.Invoke(); return; }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                var order = new[] { Models, Licenses, Previous, Next, Copy, Retry, Close };
                var events = EventSystem.current;
                if (events == null) return;
                int current = Array.FindIndex(order, b => b.gameObject == events.currentSelectedGameObject);
                bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (current < 0) current = backwards ? 0 : -1;
                for (int step = 1; step <= order.Length; step++)
                {
                    var button = order[(current + (backwards ? -step : step) + order.Length) % order.Length];
                    if (!button.IsActive() || !button.IsInteractable()) continue;
                    events.SetSelectedGameObject(button.gameObject);
                    break;
                }
            }
            float overflow = Scroll.content.rect.height - Scroll.viewport.rect.height;
            float page = overflow > 0 ? Scroll.viewport.rect.height * 0.85f / overflow : 1;
            if (Input.GetKeyDown(KeyCode.PageDown)) Scroll.verticalNormalizedPosition -= page;
            if (Input.GetKeyDown(KeyCode.PageUp)) Scroll.verticalNormalizedPosition += page;
            if (Input.GetKeyDown(KeyCode.Home)) Scroll.verticalNormalizedPosition = 1;
            if (Input.GetKeyDown(KeyCode.End)) Scroll.verticalNormalizedPosition = 0;
            Scroll.verticalNormalizedPosition = Mathf.Clamp01(Scroll.verticalNormalizedPosition);
        }
    }
}
