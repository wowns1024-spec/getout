namespace GetOut.UI
{
    /// <summary>
    /// 결과 화면 한 장. <b>UI 는 승패를 계산하지 않는다</b> — 생존 인원이나 관전 목록으로
    /// 추론하지 않고, Host 가 확정해 공급한 값을 그대로 그린다(승인본 §2 판단 경계 1).
    ///
    /// <para>
    /// 승패·이유·개인 결과는 <b>문구 그대로</b> 받는다. 승인본의 「집주인 패배」·「탈출함」은
    /// 시안용 예시라 UI 가 상수로 굳히면 안 되고, 실제 결과 종류에 맞는 매핑은 공급값이
    /// 확정된 뒤 C6 에서 붙인다.
    /// </para>
    /// </summary>
    public sealed class ResultScreenSnapshot
    {
        /// 화면을 띄울 수 있는가. 거짓이면 아무것도 그리지 않는다.
        /// <b>확정 결과가 있거나 게시 실패 진단이 있으면 참이다</b> — 둘 다 없을 때만 거짓이다.
        public bool IsShown;

        /// <summary>
        /// 확정 결과를 그릴 수 있는가. <b><see cref="IsShown"/> 과 다르다</b> —
        /// 경기는 끝났는데 결과가 안 올라온 동안에는 화면은 뜨고 결과 자리만 빈다.
        /// 거짓이면 승패·이유·개인 결과를 그리지 않는다. <b>빈 문자열을 큰 제목 자리에 두지 않는다.</b>
        /// </summary>
        public bool HasResult;

        // --- 게시 실패 진단 (C7) ---

        /// <summary>
        /// 실패 배너 본문. <b>비어 있으면 배너가 없다.</b> 제목은 View 가 키에서 직접 읽는다.
        ///
        /// <para>
        /// <b>이것은 패배 판정이 아니다</b> — 자동 이탈도, 재시도 중단도 아니다.
        /// 공급 계약이 「결과가 나왔어야 하는데 아직 못 받았다」로 못박아 둔 진단이고,
        /// 늦게라도 게시가 성공하면 사라지고 정상 결과로 바뀐다.
        /// <b>UI 가 이 상태를 숨겨 우회하지 않는다.</b>
        /// </para>
        /// </summary>
        public string FailureText;

        /// <summary>
        /// 실패의 종류와 시도 횟수. <b>화면에 그리지 않는다</b> — 검사 요약에만 넣는다.
        /// 사용자에게 내부 열거형 이름을 보이지 않으면서 진단은 잃지 않으려는 자리다.
        /// </summary>
        public string FailureDetail;

        // --- 전체 결과 ---

        /// 경기 결과 한 줄(예: 「집주인 패배」). 공급 문구를 그대로 쓴다.
        public string Outcome;

        /// 그 이유 한 줄(예: 「돈보따리가 반출되었습니다.」). 없으면 비운다.
        public string Reason;

        // --- 개인 결과 ---

        /// 내 닉네임. 사용자 입력이라 길 수 있다 — 화면은 말줄임으로 처리한다(§5).
        public string Nickname;

        /// 내 개인 결과 한 줄(예: 「탈출함」). <b>개인 탈출과 개인 승리는 다르다.</b>
        public string PersonalOutcome;

        /// 내가 도둑인가. 역할 뱃지 색을 가르는 값이며 Host 여부와 무관하다.
        public bool IsThief;

        // 통계 미제공은 숨긴다. 제공된 0회 및 종료 시 비속박과 구분한다.
        public bool HasStatistics;
        public string RestraintCount;
        public string RescueCount;
        public string RestrainedAtEnd;

        // --- 다음 행동 ---

        /// 내가 Host 인가. <b>Host 와 집주인을 동일시하지 않는다</b>(§2 판단 경계 2).
        /// Host 만 전원 복귀 행동을 갖고, 비-Host 에게는 비활성 버튼 대신 기다림 문장을 보인다.
        public bool IsHost;

        /// 전원 복귀를 지금 누를 수 있는가. 요청 중이거나 공급이 거절하면 거짓이다.
        /// <b>버튼이 그려졌다는 사실이 실행 가능을 뜻하지 않는다</b>(§5).
        public bool CanReturnParty;

        /// 경기 나가기를 지금 누를 수 있는가.
        public bool CanLeave;

        // --- 나가기 확인창 ---

        /// 확인창이 열려 있는가. 열린 동안 배경 버튼은 입력을 받지 않는다(§5).
        public bool ConfirmOpen;

        /// <summary>그릴 것이 있는가.</summary>
        public bool HasAnything => IsShown;

        /// <summary>실패 배너를 그리는가.</summary>
        public bool HasFailure => !string.IsNullOrEmpty(FailureText);
    }
}
