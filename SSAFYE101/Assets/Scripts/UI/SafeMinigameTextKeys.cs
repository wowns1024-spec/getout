using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 금고 미니게임 문구 키. <c>UI/SafeMinigameKo</c> · <c>UI/SafeMinigameEn</c> 두 표가 같은 키를 갖는다.
    /// 표를 만드는 쪽은 <c>Editor/SafeMinigameLocalizationSetup.cs</c> 이며 <b>여기 상수를 그대로 쓴다</b> —
    /// 키를 양쪽에 따로 적으면 한쪽만 고쳐져도 빈 문자열이 조용히 나간다.
    /// </summary>
    public static class SafeMinigameTextKeys
    {
        public const string KoTable = "UI/SafeMinigameKo";
        public const string EnTable = "UI/SafeMinigameEn";

        // 공통 프레임
        public const string StageDial = "safe.stage.dial";
        public const string StageLock = "safe.stage.lock";
        public const string StageOpen = "safe.stage.open";
        public const string StageStep = "safe.stage.step";        // "{0}/3"
        // 아래 셋과 1단계의 미스·기록 키는 2026-09-20 시안에서 화면에서 내렸다. 값은 여전히 피드로 오고
        // 번역도 그대로 있어, 다시 그리기로 하면 View 에서 붙이기만 하면 된다 — 그래서 지우지 않는다.
        public const string BeepLabel = "safe.beep.label";
        public const string ReleaseHint = "safe.release.hint";
        public const string TeamHint = "safe.team.hint";

        // 1단계. 버튼 글리프(× ← OK)는 언어 중립이라 표에 두지 않는다.
        public const string DialMiss = "safe.dial.miss";           // "미스 {0} · 다음 삑까지 {1}회"
        public const string DialTotal = "safe.dial.total";         // "총 {0}회"
        public const string DialTruncated = "safe.dial.truncated"; // "총 {0}회 중 최근 {1}회"
        public const string DialEmpty = "safe.dial.empty";
        public const string DialRecord = "safe.dial.record";       // "{0}  {1}S {2}B"

        // 2단계 자물쇠 — 바·존·마커는 값으로 그리고 문구는 힌트·연속 수만
        public const string LockHint = "safe.lock.hint";
        public const string LockStreak = "safe.lock.streak";     // "연속 {0}/{1}"

        // 3단계 개방 — 게이지는 값으로 그리고 문구는 힌트·백분율만
        public const string OpenHint = "safe.open.hint";
        public const string OpenProgress = "safe.open.progress"; // "{0}%"

        // 거부 사유
        public const string DenyWrongRole = "safe.deny.wrongRole";
        public const string DenyAlreadyOpened = "safe.deny.alreadyOpened";
        public const string DenyAlreadyReserved = "safe.deny.alreadyReserved";
        public const string DenyTooFar = "safe.deny.tooFar";
        public const string DenyNoLineOfSight = "safe.deny.noLineOfSight";
        public const string DenyIncapacitated = "safe.deny.incapacitated";
        public const string DenyRestrained = "safe.deny.restrained";

        /// <summary>
        /// 거부 사유 → 문구 키. <c>AlreadyOperating</c> 은 <b>일부러 비운다</b> —
        /// 내가 이미 조작 중일 때의 중복 요청이라 사용자에게 알릴 것이 없다(문서 §6 "표시 생략 가능").
        /// 모르는 값도 빈 문자열이다: 공급자가 뒤에 추가해도 UI 가 엉뚱한 문구를 띄우지 않는다.
        /// </summary>
        public static string DenyKey(SafeOperationDenyReason reason) => reason switch
        {
            SafeOperationDenyReason.WrongRole => DenyWrongRole,
            SafeOperationDenyReason.AlreadyOpened => DenyAlreadyOpened,
            SafeOperationDenyReason.AlreadyReserved => DenyAlreadyReserved,
            SafeOperationDenyReason.TooFar => DenyTooFar,
            SafeOperationDenyReason.NoLineOfSight => DenyNoLineOfSight,
            SafeOperationDenyReason.ActorIncapacitated => DenyIncapacitated,
            SafeOperationDenyReason.ActorRestrained => DenyRestrained,
            _ => string.Empty,
        };
    }
}
