using System;
using GetOut.Core;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>승인된 작은 HUD에 실제 함정 피드와 언어 테이블을 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class HomeownerTrapLoadoutRuntime : MonoBehaviour
    {
        private int? _scene;
        private bool _allowed;
        private StringTable _ko, _en;
        private HomeownerTrapLoadoutSource _source;
        private InputAction _wheelAction, _cancelAction, _pointAction;
        private InputActionAsset _uiActions;
        private InputAction _originalWheel;
        private bool _bindingsDirty;
        private bool _open, _releasePending, _cancelPending, _focused;
        private int _openedFrame, _anchor;
        private string[] _openIds;
        private string _binding = string.Empty;
        private readonly TrapWorkFeedbackMemory _workMemory = new();
        public HomeownerTrapHudView View { get; private set; }
        public HomeownerTrapPreviewView PreviewView { get; private set; }
        public HomeownerTrapHudSnapshot CurrentSnapshot => _source?.CurrentSnapshot;

        public void Initialize(int sceneHandle)
        {
            if (_scene.HasValue || sceneHandle != gameObject.scene.handle)
                throw new InvalidOperationException("함정 HUD는 소유 게임 씬에서 한 번만 초기화해야 합니다.");
            _scene = sceneHandle;
            _focused = Application.isFocused;
            _ko = Resources.Load<StringTable>("UI/TrapLoadoutKo");
            _en = Resources.Load<StringTable>("UI/TrapLoadoutEn");
            if (_ko == null || _en == null) throw new InvalidOperationException("함정 HUD 언어 테이블이 없습니다.");
            View = gameObject.AddComponent<HomeownerTrapHudView>();
            PreviewView = gameObject.AddComponent<HomeownerTrapPreviewView>();
            PreviewView.Initialize(sceneHandle);
            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect(); else { View.enabled = false; PreviewView.enabled = false; }
        }
        public void SetPresentationAllowed(bool allowed) { _allowed = allowed; Refresh(); }
        private void Connect()
        {
            if (!_scene.HasValue || _source != null) return;
            _source = new HomeownerTrapLoadoutSource(_scene.Value, _workMemory);
            ConnectInput();
            _source.SetCopy(UiLanguage.IsKorean ? _ko : _en);
            UiLanguage.Changed += LanguageChanged;
            SceneManager.sceneUnloaded += Unloaded;
            View.enabled = true; View.Bind(_source); Refresh();
            PreviewView.enabled = PreviewView.IsPrepared;
        }
        private void LanguageChanged(bool korean) { _source?.SetCopy(korean ? _ko : _en); Refresh(); }
        private void Refresh()
        {
            _source?.SetPresentationAllowed(_allowed && UiLanguage.IsReady);
            _source?.Refresh();
            PreviewView?.SetPresentationAllowed(_allowed && UiLanguage.IsReady);
            if (_open && !CanKeepOpen()) CloseWheel();
        }
        private void ConnectInput()
        {
            // 원본 Action을 복제하므로 다른 아바타의 공유 Action 활성 상태를 변경하지 않는다.
            var reference = Resources.Load<InputActionReference>("UI/TrapWheelAction");
            var ui = Resources.Load<TextAsset>("UI/InGameMenuInput");
            if (reference?.action == null || ui == null) throw new InvalidOperationException("함정 휠 입력 리소스가 없습니다.");
            _wheelAction = reference.action.Clone();
            _originalWheel = reference.action;
            RefreshBindings();
            InputSystem.onActionChange += BindingChanged;
            _uiActions = InputActionAsset.FromJson(ui.text);
            _cancelAction = _uiActions.FindAction("UI/Cancel", true);
            _pointAction = _uiActions.FindAction("UI/Point", true);
            _wheelAction.performed += Pressed;
            _wheelAction.canceled += Released;
            _cancelAction.performed += Cancelled;
            _wheelAction.Enable(); _cancelAction.Enable(); _pointAction.Enable();
            PresentInput(-1);
        }
        private void BindingChanged(object changed, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged && _originalWheel != null &&
                (ReferenceEquals(changed, _originalWheel.actionMap.asset) || ReferenceEquals(changed, _originalWheel.actionMap) ||
                 changed is InputAction action && ReferenceEquals(action.actionMap, _originalWheel.actionMap))) _bindingsDirty = true;
        }
        private void RefreshBindings()
        {
            _bindingsDirty = false;
            if (_originalWheel == null || _wheelAction == null) return;
            // 복제한 휠도 설정 변경/초기화를 따라가되 공유 원본의 활성 상태는 건드리지 않는다.
            for (int i = 0; i < _originalWheel.bindings.Count; i++)
            {
                var binding = _originalWheel.bindings[i];
                if (_wheelAction.bindings[i].overridePath == binding.overridePath) continue;
                if (binding.overridePath == null) _wheelAction.RemoveBindingOverride(i);
                else _wheelAction.ApplyBindingOverride(i, binding.overridePath);
            }
            var map = _originalWheel.actionMap;
            _source.SetWorkBindings(map.FindAction("Interact", true).GetBindingDisplayString(0),
                map.FindAction("Fire", true).GetBindingDisplayString(0), map.FindAction("AltFire", true).GetBindingDisplayString(0));
            _binding = _wheelAction.GetBindingDisplayString(0);
            PresentInput(-1);
        }
        private void PresentInput(int candidate) => _source?.SetInputPresentation(
            _binding, _open, _anchor, candidate);
        private void Pressed(InputAction.CallbackContext context)
        {
            Refresh();
            var snapshot = CurrentSnapshot;
            if (_open || !_focused || !_scene.HasValue || snapshot?.Visible != true || snapshot.Items.Count < 2 ||
                Mouse.current == null || InputFocus.IsUiFocused(_scene.Value)) return;
            _openIds = new string[snapshot.Items.Count];
            for (int i = 0; i < _openIds.Length; i++) _openIds[i] = snapshot.Items[i].Id;
            _anchor = Mathf.Max(0, snapshot.SelectedIndex);
            _open = true; _releasePending = _cancelPending = false; _openedFrame = Time.frameCount;
            InputFocus.Acquire(_scene.Value, this, InputFocusKind.Overlay);
            PresentInput(-1);
            Canvas.ForceUpdateCanvases();
            Mouse.current.WarpCursorPosition(View.WheelScreenCenter);
        }
        private void Released(InputAction.CallbackContext context) { if (_open) _releasePending = true; }
        private void Cancelled(InputAction.CallbackContext context) { if (_open) _cancelPending = true; }
        private bool CanKeepOpen()
        {
            var snapshot = CurrentSnapshot;
            if (!_focused || snapshot?.Visible != true || snapshot.Items.Count < 2 || snapshot.Items.Count != _openIds.Length) return false;
            // 열어 둔 사이 종류/순서가 바뀌면 같은 방향이 다른 함정을 요청하지 않도록 취소한다.
            for (int i = 0; i < _openIds.Length; i++) if (_openIds[i] != snapshot.Items[i].Id) return false;
            return true;
        }
        private void LateUpdate()
        {
            if (_bindingsDirty) { CloseWheel(); RefreshBindings(); }
            Refresh();
            if (!_open) return;
            int candidate = Time.frameCount == _openedFrame ? -1 : View.CandidateAtScreenPoint(_pointAction.ReadValue<Vector2>());
            PresentInput(candidate);
            if (!_cancelPending && !_releasePending) return;
            // Esc의 다른 UI 콜백들이 포커스를 확인한 뒤 해제한다. 같은 Esc로 메뉴가 열리지 않는다.
            TrapKind kind = TrapKind.None;
            bool send = !_cancelPending && InputFocus.TryGetKind(_scene.Value, out var focusKind) && focusKind == InputFocusKind.Overlay &&
                candidate >= 0 && Enum.TryParse(_openIds[candidate], out kind) && kind != TrapKind.None;
            int scene = _scene.Value;
            CloseWheel();
            if (send) InteractionInputRequests.RequestHoldTrap(scene, kind);
        }
        private void CloseWheel()
        {
            bool owned = _open;
            _open = _releasePending = _cancelPending = false; _openIds = null;
            PresentInput(-1);
            if (owned && _scene.HasValue) InputFocus.Release(_scene.Value, this);
        }
        private void OnApplicationFocus(bool focused) { _focused = focused; if (!focused) CloseWheel(); }
        private void OnEnable() { if (_scene.HasValue) Connect(); }
        private void OnDisable() => Disconnect();
        private void OnDestroy() => Disconnect();
        private void Unloaded(Scene scene)
        {
            if (_scene != scene.handle) return;
            _allowed = false; Disconnect(); _scene = null; enabled = false;
        }
        private void Disconnect()
        {
            InputSystem.onActionChange -= BindingChanged;
            _originalWheel = null; _bindingsDirty = false;
            if (PreviewView != null) PreviewView.enabled = false;
            CloseWheel();
            if (_wheelAction != null)
            {
                _wheelAction.performed -= Pressed; _wheelAction.canceled -= Released;
                _wheelAction.Dispose(); _wheelAction = null;
            }
            if (_uiActions != null)
            {
                _cancelAction.performed -= Cancelled; _uiActions.Disable(); Destroy(_uiActions); _uiActions = null;
            }
            UiLanguage.Changed -= LanguageChanged;
            SceneManager.sceneUnloaded -= Unloaded;
            if (View != null) { View.Bind(null); View.enabled = false; }
            _source?.Dispose(); _source = null;
        }
    }
}
