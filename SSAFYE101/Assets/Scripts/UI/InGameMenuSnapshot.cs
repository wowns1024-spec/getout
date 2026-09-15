namespace GetOut.UI
{
    /// <summary>시스템이 공개·허용한 메뉴 상태. 보상·Host·퇴장 결과를 UI가 추정하지 않는다.</summary>
    public struct InGameMenuSnapshot
    {
        public bool Available, InputEnabled, ReduceMotion, CanOpenSettings, CanLeave, CanQuit;
        public int? InputSceneHandle;
        public string ContextId, PolicyRevision;
        public string Title, Warning, ContinueLabel, SettingsLabel, LeaveLabel, QuitLabel, BackBinding, CloseLabel;
        public string LeaveTitle, LeaveDescription, QuitTitle, QuitDescription, CancelLabel;
        public bool Allows(InGameMenuAction action) => action switch {
            InGameMenuAction.Settings => CanOpenSettings,
            InGameMenuAction.LeaveMatch => CanLeave && !string.IsNullOrWhiteSpace(LeaveTitle) && !string.IsNullOrWhiteSpace(LeaveDescription),
            InGameMenuAction.QuitGame => CanQuit && !string.IsNullOrWhiteSpace(QuitTitle) && !string.IsNullOrWhiteSpace(QuitDescription),
            _ => false
        };
    }
}
