using System;

namespace GetOut.UI
{
    public interface ISpectatorHudSource
    {
        SpectatorHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
        // 현재 명부/자격을 다시 확인하는 실제 어댑터로 요청만 전달한다.
        void RequestSwitch(SpectatorSwitchDirection direction);
    }
}
