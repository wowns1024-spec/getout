using System;

namespace GetOut.UI
{
    public interface IInGameMenuSource
    {
        InGameMenuSnapshot CurrentSnapshot { get; }
        event Action Changed;
        // 실제 퇴장/종료 권한·중복 요청 처리는 구현자가 다시 검증한다.
        void Request(InGameMenuAction action);
    }
}
