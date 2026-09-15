namespace GetOut.UI
{
    /// <summary>게임 상태를 판정하지 않고 현재 메뉴 대상과 실제 이탈 요청만 제공한다.</summary>
    public interface IInGameMenuRuntimeContext
    {
        bool Ready { get; }
        int SceneHandle { get; }
        string ContextId { get; }
        string LeavePolicy { get; }
        void RequestLeave();
    }
}
