using System;
using System.Collections.Generic;
using GetOut.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>기존 UI Action·Localization 테이블·세션 요청을 승인 메뉴에 연결한다.</summary>
    public sealed class InGameMenuRuntime : MonoBehaviour, IInGameMenuSource
    {
        private IInGameMenuRuntimeContext _context;
        private InputActionAsset _actions;
        private InputAction _back;
        private StringTable _ko, _en;
        private GameObject _events;
        private EventSystem _previousEvents;
        private bool _previousEnabled;
        private GameObject _previousSelection;
        private readonly List<InputActionReference> _references = new();
        private string _signature;
        private bool _requested;
        private bool _focused;
        private InGameSettingsRuntimeSource _settingsSource;
        private InputAction _tab, _reverseTab;
        private bool _pendingTab, _pendingReverseTab;
        public InGameMenuView View { get; private set; }
        public InGameSettingsView SettingsView { get; private set; }
        public InGameSettingsRuntimeSource SettingsSource => _settingsSource;
        public event Action Changed;
        public InputAction BackAction => _back;
        public bool IsReady => _context != null && _context.Ready && UiLanguage.IsReady && _ko != null && _en != null;
        private string Text(string key) => (UiLanguage.IsKorean ? _ko : _en)?.GetEntry(key)?.LocalizedValue ?? "";
        private string BackLabel()
        {
            if (_back != null) foreach (var control in _back.controls)
                if (control.device is Keyboard) return string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName;
            return "";
        }
        public InGameMenuSnapshot CurrentSnapshot => new()
        {
            Available = IsReady, InputEnabled = _focused && !_requested, InputSceneHandle = _context?.SceneHandle,
            ContextId = _context?.ContextId, PolicyRevision = _context?.LeavePolicy + ":" + UiLanguage.IsKorean,
            CanLeave = IsReady && !_requested, CanOpenSettings = _settingsSource?.Ready == true, CanQuit = false,
            Title = Text("title"), Warning = Text("warning"), ContinueLabel = Text("continue"), SettingsLabel = Text("settings"),
            LeaveLabel = Text("leave"), QuitLabel = Text("quit"), CloseLabel = Text("close"), CancelLabel = Text("cancel"),
            BackBinding = BackLabel(),
            LeaveTitle = Text("leave-title"), LeaveDescription = Text("leave-" + _context?.LeavePolicy),
            QuitTitle = Text("quit-title"), QuitDescription = Text("quit-" + _context?.LeavePolicy)
        };
        public void Initialize(IInGameMenuRuntimeContext context, UiPreferencesService preferences = null)
        {
            if (_context != null) throw new InvalidOperationException("메뉴 Runtime을 중복 초기화할 수 없습니다.");
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _focused = Application.isFocused;
            _ko = Resources.Load<StringTable>("UI/MenuKo"); _en = Resources.Load<StringTable>("UI/MenuEn");
            var json = Resources.Load<TextAsset>("UI/InGameMenuInput");
            if (json == null || _ko == null || _en == null) throw new InvalidOperationException("본게임 메뉴 입력/언어 에셋이 없습니다.");
            _actions = InputActionAsset.FromJson(json.text); _back = _actions.FindAction("UI/Cancel", true); _back.performed += HandleBack; _back.Enable();
            View = gameObject.AddComponent<InGameMenuView>(); View.Bind(this); View.OpenChanged += SetEvents;
            _settingsSource = new InGameSettingsRuntimeSource(preferences ?? UiPreferencesBootstrap.Service,
                () => IsReady && !_requested, () => _focused, context.SceneHandle, context.ContextId);
            SettingsView = gameObject.AddComponent<InGameSettingsView>(); SettingsView.Bind(_settingsSource, View);
            SettingsView.SetApplicationFocused(_focused);
            // UI 소유 Action에만 설정 탭 순환을 추가한다. Player 바인딩은 건드리지 않는다.
            _tab = new InputAction("SettingsNext", InputActionType.Button, "<Keyboard>/tab");
            _reverseTab = new InputAction("SettingsPrevious", InputActionType.Button);
            _reverseTab.AddCompositeBinding("ButtonWithOneModifier").With("Modifier", "<Keyboard>/shift").With("Button", "<Keyboard>/tab");
            _tab.performed += ForwardTab; _reverseTab.performed += BackwardTab; _tab.Enable(); _reverseTab.Enable();
            UiLanguage.Initialize();
        }
        private InputActionReference Reference(string name)
        {
            var reference = InputActionReference.Create(_actions.FindAction("UI/" + name, true)); _references.Add(reference); return reference;
        }
        private void PrepareEvents()
        {
            if (_events != null) return;
            _events = new GameObject("InGameMenuEvents"); _events.SetActive(false); _events.transform.SetParent(transform, false);
            _events.AddComponent<EventSystem>(); var module = _events.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = _actions; module.point = Reference("Point"); module.leftClick = Reference("Click");
            module.move = Reference("Navigate"); module.submit = Reference("Submit"); module.scrollWheel = Reference("ScrollWheel");
            // Cancel을 두 경로에서 소비해 모달과 메뉴를 같은 프레임에 닫지 않는다.
            module.cancel = null;
        }
        private void SetEvents(bool open)
        {
            if (open)
            {
                _settingsSource?.OpenSession();
                PrepareEvents(); _previousEvents = EventSystem.current;
                if (_previousEvents != null) { _previousEnabled = _previousEvents.enabled; _previousEvents.enabled = false; }
                _events.SetActive(true); EventSystem.current = _events.GetComponent<EventSystem>();
                EventSystem.current.SetSelectedGameObject(View.ContinueButton.gameObject);
            }
            else { _settingsSource?.CloseSession(); RestoreEvents(); }
        }
        private void RestoreEvents()
        {
            var mine = _events != null ? _events.GetComponent<EventSystem>() : null;
            // 경기 종료 화면이 먼저 인수했으면 메뉴의 늦은 닫기가 입력을 빼앗지 않는다.
            var canRestore = mine != null && (EventSystem.current == mine || EventSystem.current == null);
            if (_events != null) _events.SetActive(false);
            if (_previousEvents != null && canRestore)
            {
                _previousEvents.enabled = _previousEnabled;
                if (_previousEnabled && _previousEvents.isActiveAndEnabled)
                {
                    EventSystem.current = _previousEvents;
                    _previousEvents.SetSelectedGameObject(_previousSelection);
                }
            }
            _previousEvents = null;
            _previousSelection = null;
            // UI 모듈 비활성화가 자체 Cancel Action까지 껐어도 메뉴 재진입 통로는 유지한다.
            _back?.Enable();
        }
        private void Update()
        {
            if (_context == null) return;
            // 사운드 통로가 뒤늦게 서는 것을 여기서 잡는다. Multi-Peer 에서 Fusion 이 Awake 뒤에 씬 오브젝트를
            // 러너 씬으로 옮기므로(-390 실기: 씬 핸들 -6684 → -29130) 세션 시작 직후 한 프레임은 조회가 거짓이다.
            // <b>시그니처에 넣지 않으면 그 한 프레임이 고착된다</b> — 음량 세 줄이 「사운드 없음」으로 굳고,
            // 설정을 닫았다 다시 열기 전에는 풀리지 않는다.
            bool sound = LocalSoundControl.TryGet(gameObject.scene.handle, out _);
            string next = IsReady + ":" + _context.ContextId + ":" + _context.LeavePolicy + ":" + UiLanguage.IsKorean + ":" + _focused + ":" + sound;
            if (next != _signature) { _signature = next; Changed?.Invoke(); _settingsSource?.Refresh(); }
        }
        private void HandleBack(InputAction.CallbackContext context) => RouteBack();
        private void OnApplicationFocus(bool focused) { _focused = focused; SettingsView?.SetApplicationFocused(focused); Changed?.Invoke(); _settingsSource?.Refresh(); }
        private void ForwardTab(InputAction.CallbackContext context) => _pendingTab = true;
        private void BackwardTab(InputAction.CallbackContext context) { _pendingTab = true; _pendingReverseTab = true; }
        private void LateUpdate()
        {
            // Tab과 Shift+Tab이 같은 입력 이벤트에서 발생해도 Action 처리 순서와 무관하게 한 번만 이동한다.
            if (_pendingTab && _focused && SettingsView != null && SettingsView.IsOpen) SettingsView.MoveTab(_pendingReverseTab);
            _pendingTab = _pendingReverseTab = false;
        }
        public void RouteBack()
        {
            if (!isActiveAndEnabled || !IsReady || !_focused || _requested) return;
            // 다른 모달/휠/개발용 입력 소유권을 메뉴가 빼앗지 않는다.
            if (!View.IsOpen && InputFocus.IsUiFocused(_context.SceneHandle)) return;
            if (!View.IsOpen) _previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (SettingsView != null && SettingsView.IsOpen) SettingsView.HandleBack();
            else View.HandleBack();
        }
        public void Request(InGameMenuAction action)
        {
            if (!IsReady || !_focused || _requested) return;
            if (action == InGameMenuAction.Settings) { if (_settingsSource?.Ready == true) SettingsView.Open(); return; }
            if (action != InGameMenuAction.LeaveMatch) return;
            _requested = true; Changed?.Invoke();
            try { _context.RequestLeave(); }
            catch (Exception error)
            {
                _requested = false; View.ResetPendingRequest(); Changed?.Invoke();
                Debug.LogException(error);
            }
        }
        private void OnDisable()
        {
            _settingsSource?.CloseSession(); if (SettingsView != null) SettingsView.enabled = false;
            _tab?.Disable(); _reverseTab?.Disable();
            if (View != null) View.enabled = false;
            RestoreEvents(); _actions?.Disable();
        }
        private void OnEnable() { if (_context != null) { if(View != null) View.enabled = true; if(SettingsView != null) SettingsView.enabled = true; _back?.Enable(); _tab?.Enable(); _reverseTab?.Enable(); } }
        private void OnDestroy()
        {
            _settingsSource?.Dispose(); _tab?.Dispose(); _reverseTab?.Dispose();
            if (_back != null) _back.performed -= HandleBack;
            RestoreEvents(); _actions?.Disable(); if (_actions != null) Destroy(_actions);
            foreach (var reference in _references) if (reference != null) Destroy(reference);
        }
    }
}
