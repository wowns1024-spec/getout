namespace GetOut.UI
{
    /// <summary>
    /// 결과 화면 문구 키. 문구는 <c>docs/ui_ux/styleframes/GetOut_AlphaResult_v1_spec.md</c> §4 승인본이다.
    /// 표를 만드는 쪽은 <c>Editor/ResultScreenLocalizationSetup.cs</c> 이며 여기 상수를 그대로 쓴다.
    ///
    /// <para>
    /// <b>승패·이유·개인 결과 문구는 여기에 없다.</b> 승인본의 「집주인 패배」·「탈출함」은
    /// 시안 비교용 예시값이고, 실제 문구는 확정된 공급값에 맞춰 따로 매핑한다(§2 시안용 예시 데이터).
    /// 예시를 상수로 굳히면 그것이 곧 계약이 된다.
    /// </para>
    /// </summary>
    public static class ResultScreenTextKeys
    {
        public const string KoTable = "UI/ResultKo";
        public const string EnTable = "UI/ResultEn";

        // 기존 Host 복제 속박 통계. 체포 결과와 속박 성공 횟수는 다른 값이다.
        public const string StatisticsRestrain = "result.statistics.restrain";
        public const string StatisticsRestrained = "result.statistics.restrained";
        public const string StatisticsRescue = "result.statistics.rescue";
        public const string StatisticsAtEnd = "result.statistics.at-end";
        public const string StatisticsYes = "result.statistics.yes";
        public const string StatisticsNo = "result.statistics.no";
        public const string StatisticsCount = "result.statistics.count";
        public const string StatisticsCountAtLeast = "result.statistics.count-at-least";

        // 머리
        public const string MatchEnded = "result.match.ended";          // 전체 경기 종료
        public const string PersonalTitle = "result.personal.title";    // 내 결과

        // 상단 바·역할 표기 — <b>승인본 §4 문구표에 없다.</b> 표에 없어서 시안 PNG 4장의 글자를
        // 직접 읽어 맞췄다(2026-09-17 대조).
        //
        // <b>라벨은 대문자, 값은 첫 글자만이 이 시안의 규칙이다</b> — 「MATCH RESULTS · HOST」,
        // 「THIEF · YOU」는 라벨이고 「Homeowner defeated」·「Escaped」는 값이다. 아래 여섯은 전부 라벨.
        //
        // <b>집주인 캡션만 시안 근거가 없다</b> — 승인 시안 8장이 전부 도둑 시점이라 그 칸이 찍힌
        // 화면이 없다. §4 표가 결과 줄에서 이미 「집주인」·「Homeowner」를 쓰고 있어 용어를 따랐다.
        public const string Context = "result.context";                  // 경기 결과
        public const string ContextHost = "result.context.host";         // 방장
        public const string ContextParticipant = "result.context.participant";
        public const string RoleThief = "result.role.thief";             // 도둑
        public const string RoleHomeowner = "result.role.homeowner";     // 집주인
        public const string RoleYou = "result.role.you";                 // 나

        // Host 복귀 묶음
        public const string ReturnTitle = "result.return.title";
        public const string ReturnBody = "result.return.body";
        public const string ReturnAction = "result.return.action";

        // 참가자 기다림 묶음 — 비활성 버튼을 대신 보여주지 않는다(§2 판단 경계 3)
        public const string WaitingTitle = "result.waiting.title";
        public const string WaitingBody = "result.waiting.body";

        // 개인 나가기
        public const string LeaveNotice = "result.leave.notice";
        public const string LeaveAction = "result.leave.action";

        // --- C6 공급값 매핑 문구 ---
        //
        // <b>승인본 §4 표에 없다.</b> 시안의 「집주인 패배」·「탈출함」은 예시값이라
        // 상수로 굳히지 않고, 실제로 공급되는 열거형 값에 하나씩 맞춰 새로 잡았다.
        //
        // <b>시안의 이유 예시 「돈보따리가 반출되었습니다.」는 이유 줄에 오지 않는다</b>
        // (2026-09-17 Interaction 확인). <c>MatchEndReason</c> 에 반출 항목이 빠진 것이 아니라
        // <b>반출과 종료 이유가 서로 다른 축이다.</b>
        //
        // 반출은 그 도둑의 개인 결과 <c>Victory</c> 로 확정되고, 경기는 그 뒤 네 이유 중
        // 아무것으로나 끝난다 — <c>AllThievesRestrained</c> 분기 주석이 「이미 돈보따리가
        // 반출되었다면 집주인의 패배는 유지하고」라고 적어 둔 것이 그 증거다.
        // <b>반출된 판이 특정 이유로 끝나지 않는다.</b>
        //
        // 반출 여부는 <c>HomeownerWins</c> 가 답한다 — 정의가
        // <c>IsEnded &amp;&amp; !_moneyBag.IsExtracted</c>(<c>MatchResolution.cs:83</c>)라,
        // <b>확정 스냅샷에서는 거짓이 곧 반출됨이다.</b> 우리는 확정된 것만 읽으므로
        // 그 값으로 반출을 말하는 것은 규칙 재계산이 아니라 같은 값의 다른 문구다.
        //
        // 아래 이유 넷은 열거형 주석의 GAME_RULES 문장을 옮긴 것이고 그대로 승인받았다.

        // 승패 한 줄 — <c>MatchResultSnapshot.HomeownerWins</c> 를 그대로 옮긴다.
        // <b>도둑 결과 목록에서 계산하지 않는다</b>(계약 주석: 받는 쪽에서 다시 계산하면 규칙이 두 곳이 된다).
        public const string OutcomeHomeownerWin = "result.outcome.homeowner.win";
        public const string OutcomeHomeownerLose = "result.outcome.homeowner.lose";

        // 반출 여부 한 줄 — <c>HomeownerWins</c> 를 뒤집어 읽는다. <b>이유 줄의 앞 문장이다.</b>
        //
        // 승인본 시안이 이 자리에 「돈보따리가 반출되었습니다.」를 두었고, 그것이 집주인이 진
        // 이유다. 종료 이유만 남기면 <b>화면이 「왜 졌는지」를 말하지 않게 된다</b> —
        // 「집주인 패배 / 모든 도둑의 결과가 확정되었습니다」는 패배 원인을 가린다.
        //
        // 반출된 쪽 문구는 승인본 §4 표 그대로다. 반대쪽은 표에 없어서 <b>공급값을 그대로
        // 뒤집은 중립 문장</b>으로 뒀다 — 「지켜냈습니다」 같은 말은 값에 없는 뉘앙스를 더한다.
        public const string ExtractionDone = "result.extraction.done";
        public const string ExtractionNone = "result.extraction.none";

        // 종료 이유 한 줄 — <c>MatchEndReason</c>. <c>None</c> 은 게시가 거절되므로 문구가 없다.
        public const string ReasonEscapeRoutesExhausted = "result.reason.escapeRoutesExhausted";
        public const string ReasonAllThievesRestrained = "result.reason.allThievesRestrained";
        public const string ReasonAllOutcomesSettled = "result.reason.allOutcomesSettled";
        public const string ReasonPoliceArrived = "result.reason.policeArrived";

        // 개인 결과 한 줄 — <c>PersonalOutcome</c>. <c>Undetermined</c> 는 게시되지 않으므로 문구가 없다.
        // <b>Victory 와 Escaped 는 다르다</b> — 돈보따리 없이 탈출한 도둑은 탈출함이고 승리가 아니다.
        public const string PersonalVictory = "result.personal.victory";
        public const string PersonalEscaped = "result.personal.escaped";
        public const string PersonalArrested = "result.personal.arrested";
        public const string PersonalDisconnected = "result.personal.disconnected";

        // 집주인의 개인 결과 — <b>집주인은 <c>ThiefOutcomes</c> 에 들어오지 않는다</b>(완전성 조건이 거절한다).
        // 그래서 개인 줄이 비는데, 빈 줄을 두면 집주인만 결과가 없는 화면이 된다.
        // 공급된 <c>HomeownerWins</c> 를 그대로 옮긴다 — 계산이 아니라 같은 값의 다른 자리다.
        public const string PersonalHomeownerWin = "result.personal.homeowner.win";
        public const string PersonalHomeownerLose = "result.personal.homeowner.lose";

        // --- C7 게시 실패 진단 ---
        //
        // <b>승인본에 실패 문구가 없다.</b> 시안 8장은 전부 결과가 도착한 화면이다.
        //
        // 문구는 계약 주석이 못박아 둔 뜻만 옮긴다 — <b>패배도, 이탈도, 재시도 중단도 아니고</b>
        // 「결과가 나왔어야 하는데 아직 못 받았다」이다. 늦게라도 게시가 성공하면 사라지므로
        // 「도착하면 표시된다」는 약속은 계약이 실제로 보장하는 범위 안이다.
        public const string FailureTitle = "result.failure.title";
        public const string FailureBody = "result.failure.body";

        // 나가기 확인창
        public const string ConfirmTitle = "result.confirm.title";
        public const string ConfirmHostImpact = "result.confirm.hostImpact";   // Host 에게만 덧붙인다
        public const string ConfirmBody = "result.confirm.body";               // 공통
        public const string ConfirmCancel = "result.confirm.cancel";           // 안전 행동
    }
}
