using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>Player가 쓰는 Action 참조를 읽기만 한다. 입력을 활성화하거나 요청을 보내지 않는다.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-20)]
    public sealed class InteractionPromptRuntime : MonoBehaviour
    {
        private int? _scene;
        private bool _allowed;
        private bool _localThief;
        private InputActionReference _input;
        private StringTable _ko, _en;
        private InteractionPromptSource _source;
        private readonly InteractionHoldFeedbackMemory _holdMemory = new();
        public InteractionPromptView View { get; private set; }
        public RescueHudView Rescue { get; private set; }
        public InteractionPromptSnapshot CurrentSnapshot => _source?.CurrentSnapshot ?? default;

        public void Initialize(int sceneHandle)
        {
            if (_scene.HasValue) throw new InvalidOperationException("상호작용 HUD 중복 초기화");
            if (gameObject.scene.handle != sceneHandle) throw new ArgumentException("HUD와 입력 씬이 다릅니다.");
            _ko = Resources.Load<StringTable>("UI/InteractionKo");
            _en = Resources.Load<StringTable>("UI/InteractionEn");
            _input = Resources.Load<InputActionReference>("UI/InteractionInput");
            if (_ko == null || _en == null || _input?.action == null)
                throw new InvalidOperationException("상호작용 HUD 언어 또는 입력 참조가 없습니다.");
            _scene = sceneHandle;
            View = gameObject.AddComponent<InteractionPromptView>();
            View.enabled = false;
            var rescueRoot = new GameObject("RescueHud", typeof(RectTransform));
            var rect = (RectTransform)rescueRoot.transform;
            rect.SetParent(View.HudCanvas.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Rescue = rescueRoot.AddComponent<RescueHudView>();
            UiLanguage.Initialize();
            if (isActiveAndEnabled) Connect();
        }

        public void SetPresentationAllowed(bool allowed) { _allowed = allowed; Refresh(); }
        public void SetLocalThief(bool thief) { _localThief = thief; _source?.SetLocalThief(thief); }

        private void Connect()
        {
            if (!_scene.HasValue || _source != null) return;
            _source = new InteractionPromptSource(_scene.Value, _holdMemory);
            _source.SetLocalThief(_localThief);
            _source.Changed += Route;
            UiLanguage.Changed += OnLanguageChanged;
            InputSystem.onActionChange += OnActionChange;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            ApplyCopy();
            ApplyBinding();
            View.Bind(_source);
            Rescue.Bind(_source);
            Refresh();
        }

        private void ApplyCopy() => _source?.SetCopy(UiLanguage.IsKorean ? _ko : _en);
        private void ApplyBinding()
        {
            string label = string.Empty;
            var action = _input?.action;
            if (action != null)
            {
                // 현재 제품 지원 범위인 키보드/마우스의 실제 해석된 Binding만 표시한다.
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    bool resolved = false;
                    foreach (var control in action.controls)
                        if ((control.device is Keyboard || control.device is Mouse) &&
                            InputControlPath.Matches(binding.effectivePath, control)) { resolved = true; break; }
                    if (!resolved) continue;
                    label = action.GetBindingDisplayString(i);
                    break;
                }
            }
            _source?.SetBinding(label);
        }
        private void OnActionChange(object changed, InputActionChange change)
        {
            var action = _input?.action;
            if (change == InputActionChange.BoundControlsChanged && action != null &&
                (ReferenceEquals(changed, action) || ReferenceEquals(changed, action.actionMap) ||
                 ReferenceEquals(changed, action.actionMap.asset))) ApplyBinding();
        }
        private void OnLanguageChanged(bool korean) { ApplyCopy(); Refresh(); }
        private void LateUpdate() => Refresh();
        private void Refresh()
        {
            if (_source == null) return;
            _source.SetPresentationAllowed(_allowed && UiLanguage.IsReady && _input.action.enabled);
            Route();
        }
        private void Route()
        {
            bool rescue = _source != null && _source.IsRescueSnapshot && CurrentSnapshot.State != InteractionPromptState.Hidden;
            // 두 표시가 같은 공급자를 읽는다. 전환 시 기존 표시를 즉시 닫아 이중 게이지를 막는다.
            View.enabled = !rescue && CurrentSnapshot.State != InteractionPromptState.Hidden;
            Rescue.DisplayAllowed = rescue;
        }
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
            UiLanguage.Changed -= OnLanguageChanged;
            InputSystem.onActionChange -= OnActionChange;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (View != null) { View.Bind(null); View.enabled = false; }
            if (Rescue != null) { Rescue.DisplayAllowed = false; Rescue.Bind(null); }
            if (_source != null) _source.Changed -= Route;
            _source?.Dispose();
            _source = null;
        }
    }
}
