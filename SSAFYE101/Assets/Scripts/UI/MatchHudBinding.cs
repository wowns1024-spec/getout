using System;
using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>현재값과 이벤트를 함께 구독하며 서비스 교체 시 이전 구독을 남기지 않는다.</summary>
    public sealed class MatchHudBinding : IDisposable
    {
        private readonly Action<MatchHudState> _present;
        private IMatchHudSource _source;
        private MatchHudState _state;
        public MatchHudBinding(Action<MatchHudState> present) => _present = present ?? throw new ArgumentNullException(nameof(present));

        public void Bind(IMatchHudSource source)
        {
            if (_source != null) _source.PhaseChanged -= HandlePhaseChanged;
            _source = source;
            if (_source != null) _source.PhaseChanged += HandlePhaseChanged;
            Refresh(true);
        }

        // 숫자는 공급 계약이 허용한 주기적 조회로 갱신하고 UI 자체 시계는 돌리지 않는다.
        public void Tick() => Refresh(false);
        public void Dispose() => Bind(null);
        private void HandlePhaseChanged(MatchPhase _) => Refresh(false);

        private void Refresh(bool force)
        {
            var next = MatchHudState.FromSnapshot(_source?.CurrentSnapshot ?? MatchPhaseSnapshot.NotReady);
            if (!force && next.Equals(_state)) return;
            _state = next;
            _present(next);
        }
    }
}
