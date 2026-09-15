using System;
using GetOut.Core;

namespace GetOut.UI
{
    /// <summary>S363 읽기 전용 소비자. 게시자 소유권과 체력 판정은 Player/Core에 남긴다.</summary>
    public sealed class CombatHealthSource : ICombatHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private bool _disposed;
        private bool _available;
        private bool _presentationAllowed;
        private float _current, _maximum;

        public CombatHudSnapshot CurrentSnapshot => !_disposed && _presentationAllowed && _available
            ? new CombatHudSnapshot(true, _current, _maximum, CombatHudWeaponState.Unknown,
                null, null, null, null, CombatHudCrosshairState.Hidden)
            : default;
        public event Action Changed;

        public CombatHealthSource(int sceneHandle)
        {
            _sceneHandle = sceneHandle;
            // 먼저 구독하고 현재값을 읽어, 이미 Spawned가 지난 뒤 만들어진 HUD도 채운다.
            LocalPlayerHealth.Changed += OnHealthChanged;
            LocalPlayerHealth.Cleared += OnHealthCleared;
            _available = LocalPlayerHealth.TryGet(sceneHandle, out _current, out _maximum);
        }

        public void SetPresentationAllowed(bool allowed)
        {
            if (_disposed || _presentationAllowed == allowed) return;
            _presentationAllowed = allowed;
            Changed?.Invoke();
        }

        private void OnHealthChanged(int sceneHandle, float current, float maximum)
        {
            if (_disposed || sceneHandle != _sceneHandle) return;
            _available = true;
            _current = current;
            _maximum = maximum;
            Changed?.Invoke();
        }

        private void OnHealthCleared(int sceneHandle)
        {
            if (_disposed || sceneHandle != _sceneHandle) return;
            _available = false;
            _current = _maximum = 0;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            LocalPlayerHealth.Changed -= OnHealthChanged;
            LocalPlayerHealth.Cleared -= OnHealthCleared;
            _available = false;
            _current = _maximum = 0;
            Changed?.Invoke();
            Changed = null;
        }
    }
}
