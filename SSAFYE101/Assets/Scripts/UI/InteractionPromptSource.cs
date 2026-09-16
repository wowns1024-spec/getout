using System;
using GetOut.Core;
using GetOut.Interaction;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>현재 공개된 조준 후보만 표시한다. 행동·성공·홀드 진행률은 추론하지 않는다.</summary>
    public sealed class InteractionPromptSource : IInteractionPromptSource, IDisposable
    {
        private readonly int _sceneHandle;
        private StringTable _copy;
        private string _binding = string.Empty;
        private bool _allowed, _disposed;
        private InteractableKind _lastKind;
        private int _lastId;
        private string _targetKey;
        public InteractionPromptSnapshot CurrentSnapshot { get; private set; }
        public event Action Changed;
        // 현재 Denial은 대상/시도 ID가 없다. 상관관계 계약 전에는 기존 대상에 피드백을 붙이지 않는다.
        public event Action<InteractionPromptSnapshot> Feedback { add { } remove { } }

        public InteractionPromptSource(int sceneHandle)
        {
            _sceneHandle = sceneHandle;
            InputFocus.Changed += OnFocusChanged;
            LocalAvatarCamera.Lost += OnCameraChanged;
            LocalAvatarCamera.Ready += OnCameraChanged;
        }

        public void SetCopy(StringTable copy) { if (_disposed) return; _copy = copy; Refresh(); }
        public void SetBinding(string binding) { if (_disposed) return; _binding = binding ?? string.Empty; Refresh(); }
        public void SetPresentationAllowed(bool allowed) { if (_disposed) return; _allowed = allowed; Refresh(); }
        private void OnFocusChanged(int scene, bool focused) { if (scene == _sceneHandle) Refresh(); }
        private void OnCameraChanged(int scene) { if (scene == _sceneHandle) Refresh(); }

        public void Refresh()
        {
            if (_disposed) return;
            var aim = AimStateFeed.Get(_sceneHandle);
            var work = TrapWorkFeed.Get(_sceneHandle);
            string key = TargetCopyKey(aim.Interactable);
            bool visible = _allowed && _copy != null && LocalAvatarCamera.IsReady(_sceneHandle) &&
                !InputFocus.IsUiFocused(_sceneHandle) && aim.IsShown && aim.HasInteractable && key != null &&
                !SafeMinigameFeed.Get(_sceneHandle).IsShown && !(work.IsShown && work.IsWorking) &&
                !TrapPreviewFeed.Get(_sceneHandle).IsShown;
            string action = visible ? _copy.GetEntry("interact")?.LocalizedValue : null;
            string target = visible ? _copy.GetEntry(key)?.LocalizedValue : null;
            if (string.IsNullOrEmpty(action) || string.IsNullOrEmpty(target))
            {
                _targetKey = null;
                Publish(default);
                return;
            }
            if (_targetKey == null || _lastKind != aim.Interactable || _lastId != aim.InteractableId)
            {
                _lastKind = aim.Interactable;
                _lastId = aim.InteractableId;
                // ID=0인 종류는 종류 단위 안내만 가능하다. 결과 식별용으로 사용하지 않는다.
                _targetKey = _sceneHandle + ":" + (int)_lastKind + ":" + _lastId;
            }
            Publish(new InteractionPromptSnapshot(_targetKey, InteractionPromptState.Available, _binding,
                action, target));
        }

        private static string TargetCopyKey(InteractableKind kind) => kind switch
        {
            InteractableKind.Door => "door",
            InteractableKind.GroundEquipment => "equipment",
            InteractableKind.MoneyBag => "money-bag",
            InteractableKind.Safe => "safe",
            InteractableKind.EscapeCar => "car",
            InteractableKind.Sewer => "sewer",
            InteractableKind.RestrainedPlayer => "player",
            // 회수 안내는 S362가 소유한다. 알 수 없는 종류도 임의 문구로 대체하지 않는다.
            _ => null
        };

        private void Publish(InteractionPromptSnapshot snapshot)
        {
            if (CurrentSnapshot.SameContent(snapshot) && CurrentSnapshot.Progress01 == snapshot.Progress01) return;
            CurrentSnapshot = snapshot;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            InputFocus.Changed -= OnFocusChanged;
            LocalAvatarCamera.Lost -= OnCameraChanged;
            LocalAvatarCamera.Ready -= OnCameraChanged;
            Publish(default);
            Changed = null;
            _copy = null;
        }
    }
}
