using System;

namespace GetOut.UI
{
    public interface IInteractionPromptSource
    {
        // 지속 상태와 일회성 결과를 분리해 확인 시간 뒤 최신 상태로 복귀할 수 있게 한다.
        InteractionPromptSnapshot CurrentSnapshot { get; }
        event Action Changed;
        event Action<InteractionPromptSnapshot> Feedback;
    }
}
