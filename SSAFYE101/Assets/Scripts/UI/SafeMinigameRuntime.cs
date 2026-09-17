using System;
using GetOut.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 금고 미니게임 화면의 수명·포커스·언어를 맡는다.
    ///
    /// <para>
    /// <b>포커스는 <see cref="InputFocusKind.Panel"/> 이다.</b> <c>Modal</c> 은 Jump 까지 0 으로 만들어
    /// 2·3단계가 영영 진행되지 않는다. Panel 은 이동·시선·Sprint·Fire·Drop·Slot·함정 휠을 막고
    /// Jump(미니게임 키)·AltFire(이탈)·Interact(빠루)를 통과시킨다.
    /// </para>
    ///
    /// <para>
    /// 획득·반환은 <b>전이 프레임에 한 번만</b> 한다. 매 프레임 Acquire 를 부르면 요청자가 쌓인다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-20)]
    public sealed class SafeMinigameRuntime : MonoBehaviour
    {
        private int? _scene;
        private bool _allowed, _focusHeld, _eventsOwned;
        private StringTable _ko, _en;
        private InputActionAsset _actions;
        private InputAction _cancel;
        private SafeMinigameSource _source;
        private GameObject _events;
        private EventSystem _previousEvents;
        private GameObject _previousSelection;
        private bool _previousEnabled;

        public SafeMinigameView View { get; private set; }
        public SafeMinigameSnapshot CurrentSnapshot => _source?.CurrentSnapshot;
        public bool HoldsFocus => _focusHeld;

        public void Initialize(int sceneHandle)
        {
            if (_scene.HasValue) throw new InvalidOperationException("금고 미니게임 중복 초기화");
            if (gameObject.scene.handle != sceneHandle) throw new ArgumentException("화면과 입력 씬이 다릅니다.");
            _ko = Resources.Load<StringTable>(SafeMinigameTextKeys.KoTable);
            _en = Resources.Load<StringTable>(SafeMinigameTextKeys.EnTable);
            if (_ko == null || _en == null) throw new InvalidOperationException("금고 미니게임 언어 표가 없습니다.");
            _scene = sceneHandle;

            var root = new GameObject("SafeMinigameView", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            View = root.AddComponent<SafeMinigameView>();

            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }

        public void SetPresentationAllowed(bool allowed)
        {
            _allowed = allowed;
            _source?.SetPresentationAllowed(allowed);
            if (!allowed) ReleaseFocus();
        }

        private void Connect()
        {
            if (!_scene.HasValue || _source != null) return;
            _source = new SafeMinigameSource(_scene.Value);
            _source.SetPresentationAllowed(_allowed);
            ApplyCopy();
            View.Bind(_source);
            UiLanguage.Changed += OnLanguageChanged;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            PrepareEvents();
            _source.Refresh();
        }

        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean ? _ko : _en);
        private void OnLanguageChanged(bool korean) { ApplyCopy(); View?.Bind(_source); }

        private void LateUpdate()
        {
            if (_source == null) return;
            _source.Refresh();
            bool shown = _allowed && _source.CurrentSnapshot.IsShown;
            if (shown && !_focusHeld) AcquireFocus();
            else if (!shown && _focusHeld) ReleaseFocus();
        }

        // --- 포커스와 입력 ---

        private void AcquireFocus()
        {
            if (!_scene.HasValue || _focusHeld) return;
            InputFocus.Acquire(_scene.Value, this, InputFocusKind.Panel);
            _focusHeld = true;
            EnableEvents(true);
            _cancel?.Enable();
        }

        private void ReleaseFocus()
        {
            if (!_focusHeld) return;
            _focusHeld = false;
            _cancel?.Disable();
            EnableEvents(false);
            if (_scene.HasValue) InputFocus.Release(_scene.Value, this);
        }

        /// <summary>
        /// 키패드는 마우스 클릭을 받으므로 EventSystem 이 필요하다. 메뉴와 같은 UI 액션 맵을
        /// 쓰되 <b>자기 인스턴스</b>를 만든다 — 같은 에셋 객체를 공유하면 한쪽이 끄면 다른 쪽도 꺼진다.
        /// </summary>
        private void PrepareEvents()
        {
            if (_events != null) return;
            var json = Resources.Load<TextAsset>("UI/InGameMenuInput");
            if (json == null) return;
            _actions = InputActionAsset.FromJson(json.text);
            _events = new GameObject("SafeMinigameEvents");
            _events.SetActive(false);
            _events.transform.SetParent(transform, false);
            _events.AddComponent<EventSystem>();
            var module = _events.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = _actions;
            module.point = Reference("Point");
            module.leftClick = Reference("Click");
            module.move = Reference("Navigate");
            module.submit = Reference("Submit");
            module.scrollWheel = Reference("ScrollWheel");
            // Cancel 은 모듈에 걸지 않고 우리가 직접 받는다 — 모듈이 소비하면 이탈 요청이 안 나간다.
            module.cancel = null;
            _cancel = _actions.FindAction("UI/Cancel", true);
            _cancel.performed += OnCancel;
        }

        private InputActionReference Reference(string name) =>
            InputActionReference.Create(_actions.FindAction("UI/" + name, true));

        private void EnableEvents(bool active)
        {
            if (_events == null) return;
            if (active)
            {
                if (_eventsOwned) return;
                _previousEvents = EventSystem.current;
                _previousSelection = _previousEvents != null ? _previousEvents.currentSelectedGameObject : null;
                if (_previousEvents != null) { _previousEnabled = _previousEvents.enabled; _previousEvents.enabled = false; }
                _events.SetActive(true);
                EventSystem.current = _events.GetComponent<EventSystem>();
                _eventsOwned = true;
            }
            else
            {
                if (!_eventsOwned) return;
                _eventsOwned = false;
                _events.SetActive(false);
                if (_previousEvents != null)
                {
                    _previousEvents.enabled = _previousEnabled;
                    if (_previousEnabled) EventSystem.current = _previousEvents;
                    _previousEvents.SetSelectedGameObject(_previousSelection);
                }
                _previousEvents = null;
                _previousSelection = null;
            }
        }

        /// Esc. 우클릭(AltFire)은 Player 입력이 같은 곳으로 보내므로 여기서 다루지 않는다.
        private void OnCancel(InputAction.CallbackContext _)
        {
            if (!_focusHeld) return;
            _source?.RequestRelease();
        }

        // --- 수명 ---

        private void OnEnable() { if (_scene.HasValue) Connect(); }
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();

        private void OnSceneUnloaded(Scene scene)
        {
            if (_scene != scene.handle) return;
            _allowed = false;
            Disconnect();
            _scene = null;
            enabled = false;
        }

        private void Disconnect()
        {
            ReleaseFocus();
            UiLanguage.Changed -= OnLanguageChanged;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (_cancel != null) { _cancel.performed -= OnCancel; _cancel.Disable(); _cancel = null; }
            if (View != null) View.Bind(null);
            _source?.Dispose();
            _source = null;
            if (_actions != null) { _actions.Disable(); _actions = null; }
        }
    }
}
