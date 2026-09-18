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

        private float _stamina, _maxStamina;
        private bool _staminaAvailable;
        public CombatHudSnapshot CurrentSnapshot => !_disposed && _presentationAllowed && _available
            ? new CombatHudSnapshot(true, _current, _maximum, CombatHudWeaponState.Unknown,
                null, null, null, null, CombatHudCrosshairState.Hidden,
                stamina: _staminaAvailable ? _stamina : (float?)null,
                maxStamina: _staminaAvailable ? _maxStamina : (float?)null)
            : default;
        public event Action Changed;

        public CombatHealthSource(int sceneHandle)
        {
            _sceneHandle = sceneHandle;
            // 먼저 구독하고 현재값을 읽어, 이미 Spawned가 지난 뒤 만들어진 HUD도 채운다.
            LocalPlayerHealth.Changed += OnHealthChanged;
            LocalPlayerHealth.Cleared += OnHealthCleared;
            _available = LocalPlayerHealth.TryGet(sceneHandle, out _current, out _maximum);
            // 스태미너는 별도 게시판이다 — 아직 게시자가 없어도 체력 HUD 는 그대로 뜬다.
            LocalPlayerStamina.Changed += OnStaminaChanged;
            LocalPlayerStamina.Cleared += OnStaminaCleared;
            _staminaAvailable = LocalPlayerStamina.TryGet(sceneHandle, out _stamina, out _maxStamina);        }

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

        private void OnStaminaChanged(int sceneHandle, float current, float maximum)
        {
            if (_disposed || sceneHandle != _sceneHandle) return;
            _staminaAvailable = true;
            _stamina = current;
            _maxStamina = maximum;
            Changed?.Invoke();
        }
        private void OnStaminaCleared(int sceneHandle)
        {
            if (_disposed || sceneHandle != _sceneHandle) return;
            _staminaAvailable = false;
            _stamina = _maxStamina = 0;
            Changed?.Invoke();
        }
        private void OnHealthCleared(int sceneHandle)        {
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
            LocalPlayerStamina.Changed -= OnStaminaChanged;
            LocalPlayerStamina.Cleared -= OnStaminaCleared;
            _available = false;
            _current = _maximum = 0;
            Changed?.Invoke();
            Changed = null;
        }
    }
}
