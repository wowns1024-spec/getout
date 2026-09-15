using System;
using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>UI 검증용 경계. 공급된 Network 계약의 의미를 바꾸지 않는다.</summary>
    public interface IMatchHudSource
    {
        MatchPhaseSnapshot CurrentSnapshot { get; }
        event Action<MatchPhase> PhaseChanged;
    }
}
