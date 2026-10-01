using System;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// 결과 화면의 제품 공급. <b>Host 가 확정해 올린 스냅샷만 읽는다</b> — 생존 인원·관전 목록·
    /// 피드 소멸 어느 것으로도 승패를 추론하지 않는다(승인본 §2 판단 경계 1).
    ///
    /// <para>
    /// <b>조회가 성공했다는 것 자체가 「확정됐다」는 뜻이다.</b> 그래서 여기에는 확정 여부를
    /// 따로 검사하는 자리가 없다 — <c>TryGetCurrentMatchResult</c> 가 거짓이면 화면을 내린다.
    /// </para>
    ///
    /// <para>
    /// <b>알림보다 조회가 먼저다.</b> <c>MatchResultSettled</c> 는 한 경기에 한 번만 나가므로
    /// 늦게 붙은 화면은 그것을 못 받는다. 생성자가 구독 직후 <see cref="Refresh"/> 를 부르는
    /// 것이 그 구간을 메운다 — 공급 쪽 주석이 「놓쳐도 조회로 읽을 수 있다」고 적어 둔 자리다.
    /// </para>
    ///
    /// <para>
    /// <b>게시 실패는 확정 결과와 겹치지 않는다.</b> <c>MatchResultStore.Settle</c> 이
    /// <c>ClearFailure</c> 를 부르고, <c>SetFailure</c> 는 확정된 판을 덮지 못하게 막혀 있다.
    /// 그래서 실패는 <b>「결과가 없는 화면」</b>으로 나타난다 — 배너를 결과 위에 얹는 것이 아니라,
    /// 결과 자리가 빈 채로 화면이 뜬다. 그 상태에서도 나가기·복귀는 살아 있어야 한다.
    /// </para>
    /// </summary>
    public sealed class NetworkResultScreenSource : IResultScreenSource, IDisposable
    {
        private readonly NetworkServices _services;
        private StringTable _copy;
        private bool _disposed;

        /// 확인창이 열려 있는가. <b>로컬 표현이다</b> — 공급에 묻지 않는다.
        private bool _confirmOpen;

        /// 전원 복귀 요청을 이미 보냈는가. <b>「보냈다」이지 「됐다」가 아니다</b>(계약 주석).
        /// 복귀 완료는 새 로비가 서는 것으로 드러나고, 이 화면은 씬과 함께 사라진다.
        private bool _returnSent;

        /// 나가기 요청을 이미 보냈는가.
        private bool _leaveSent;

        /// 이번 새로고침에서 찾은 내 명부 항목.
        private MatchParticipant _self;

        public ResultScreenSnapshot CurrentSnapshot { get; private set; } = new ResultScreenSnapshot();

        public event Action Changed;

        public NetworkResultScreenSource(NetworkServices services)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
            _services.MatchResultSettled += OnMatchChanged;
            _services.MatchResultClosed += OnMatchChanged;
            // 실패 알림도 받는다. 안 받으면 실패가 생겨도 다시 읽을 계기가 없어
            // 「경기는 끝났는데 아무 화면도 없음」으로 남는다 — 조회는 그 구간 내내 답하는데도.
            _services.MatchResultPublishFailing += OnFailing;
            Refresh();
        }

        /// <summary>현재 언어 문구 표를 갈아 끼운다.</summary>
        public void SetCopy(StringTable copy)
        {
            if (_disposed) { return; }
            _copy = copy;
            Refresh();
        }

        private void OnMatchChanged(MatchId matchId) => Refresh();

        private void OnFailing(MatchResultPublishFailure failure) => Refresh();

        /// <summary>
        /// 공급값을 다시 읽어 한 장을 만든다.
        ///
        /// <para>
        /// <b>조회 실패 사유로 화면을 가르지 않는다.</b> <c>NotSettledYet</c>·<c>ResultClosed</c>·
        /// <c>MatchChanged</c>·<c>NoSession</c> 은 전부 「지금 그릴 확정 결과가 없다」로 같다.
        /// 사유별 화면은 승인본에 없고, <c>ResultClosed</c> 는 공급 쪽 주석이
        /// 「화면을 바꾸라는 신호가 아니다」라고 못박아 둔 값이다.
        /// </para>
        /// </summary>
        public void Refresh()
        {
            if (_disposed) { return; }

            var next = new ResultScreenSnapshot();

            bool hasResult = _services.TryGetCurrentMatchResult(out MatchResultSnapshot result, out _);
            bool hasFailure = _services.TryGetPublishFailure(out MatchResultPublishFailure failure);

            if (hasResult) { Fill(next, result); }
            if (hasFailure) { FillFailure(next, failure); }

            // <b>실패만 있어도 화면은 뜬다.</b> 경기는 끝났는데 결과가 없는 상태이고,
            // 그때도 나가기와 전원 복귀는 살아 있어야 한다 — 숨기면 갇힌다.
            next.IsShown = hasResult || hasFailure;
            next.HasResult = hasResult;

            if (!next.IsShown)
            {
                // 그릴 것이 없으면 확인창도 같이 닫는다. 화면 없는 확인창이 남지 않게 한다.
                _confirmOpen = false;
            }

            Publish(next);
        }

        private void Fill(ResultScreenSnapshot next, in MatchResultSnapshot result)
        {
            next.Outcome = Text(result.HomeownerWins
                ? ResultScreenTextKeys.OutcomeHomeownerWin
                : ResultScreenTextKeys.OutcomeHomeownerLose);
            // 이유 줄은 두 문장이다 — <b>왜 졌나(반출) + 어떻게 끝났나(종료 이유).</b>
            // 둘은 서로 다른 축이다. 반출된 판도 네 이유 중 아무것으로나 끝난다.
            next.Reason = Join(
                Text(result.HomeownerWins ? ResultScreenTextKeys.ExtractionNone : ResultScreenTextKeys.ExtractionDone),
                Text(ReasonKey(result.EndReason)));

            // 내가 누구인가는 스냅샷의 명부가 정본이다 — IsSelf 가 이 스냅샷을 만든 피어 기준이라
            // 아바타가 사라진 뒤에도 남는다. 명부에서 나를 못 찾을 때만 살아 있는 명부로 물러난다.
            if (!FillSelf(next, result.Participants)) { return; }

            next.PersonalOutcome = Text(PersonalKey(_self, result));
            FillStatistics(next, result.RestraintStatistics);
        }

        private void FillStatistics(ResultScreenSnapshot next, MatchRestraintStatistics statistics)
        {
            if (statistics == null) { return; }
            if (_self.Role == FinalRole.Homeowner)
            {
                next.HasStatistics = true;
                next.RestraintCount = CountText(statistics.HomeownerRestrainCount);
                return;
            }
            if (_self.Role != FinalRole.Thief) { return; }
            foreach (var entry in statistics.Thieves)
            {
                if (entry.Id != _self.Id) { continue; }
                next.HasStatistics = true;
                next.RestraintCount = CountText(entry.RestrainedCount);
                next.RescueCount = CountText(entry.RescueCount);
                next.RestrainedAtEnd = Text(entry.RestrainedAtEnd
                    ? ResultScreenTextKeys.StatisticsYes : ResultScreenTextKeys.StatisticsNo);
                return;
            }
        }

        private string CountText(int count) => Format(count >= MatchRestraintStatistics.SaturatedCount
            ? ResultScreenTextKeys.StatisticsCountAtLeast : ResultScreenTextKeys.StatisticsCount, count);

        /// <summary>
        /// 게시가 끝내 안 올라온 상태. <b>결과 자리는 비고 배너만 선다.</b>
        ///
        /// <para>
        /// 이 화면에서도 신원과 다음 행동을 채운다 — 결과가 없다고 나가기까지 막으면
        /// 사용자가 경기에 갇힌다. Host 의 전원 복귀도 살려 둔다. 경기는 이미 끝났고
        /// (그래서 결과를 기다리는 중이고) 복귀는 그 상태에서 유효한 회복 경로다.
        /// </para>
        /// </summary>
        private void FillFailure(ResultScreenSnapshot next, in MatchResultPublishFailure failure)
        {
            // 제목은 View 가 키에서 직접 읽는다(다른 묶음과 같은 방식). 여기는 본문만 싣고,
            // 이 값이 비었는가로 배너 유무를 가른다.
            next.FailureText = Text(ResultScreenTextKeys.FailureBody);
            // 사용자에게는 내부 열거형 이름을 보이지 않는다. 진단은 검사 요약으로만 남긴다.
            next.FailureDetail = failure.Kind == MatchResultPublishFailureKind.RepeatedlyRejected
                ? $"{failure.Kind}/{failure.AttemptCount}/{failure.LastRejection}"
                : $"{failure.Kind}/{failure.AttemptCount}";

            if (next.HasResult) { return; }     // 결과가 이미 신원을 채웠다
            FillSelf(next, _services.MatchParticipants);
        }

        /// <summary>
        /// 내가 누구이고 무엇을 누를 수 있는가. <b>결과가 없어도 채운다.</b>
        /// </summary>
        /// <returns>명부에서 나를 찾았으면 참.</returns>
        private bool FillSelf(ResultScreenSnapshot next, IReadOnlyList<MatchParticipant> roster)
        {
            bool found = TryFindSelf(roster, out _self)
                         || TryFindSelf(_services.MatchParticipants, out _self);

            if (!found)
            {
                // 내가 누구인지 모르는 채로 전원 복귀 버튼을 내면 비-Host 가 그것을 누른다.
                // 나가기는 남긴다 — 신원을 몰라도 세션을 떠나는 것은 언제나 내 행동이다.
                next.CanLeave = !_leaveSent;
                return false;
            }

            next.Nickname = _self.DisplayName ?? string.Empty;
            next.IsThief = _self.Role == FinalRole.Thief;
            next.IsHost = _self.IsHost;

            // 버튼이 그려졌다는 사실이 실행 가능을 뜻하지 않는다(승인본 §5).
            // 보낸 뒤에는 거둔다 — 결과 화면 버튼을 두 번 누르는 것이 실제로 일어난다.
            next.CanReturnParty = _self.IsHost && !_returnSent && !_leaveSent;
            next.CanLeave = !_leaveSent;
            return true;
        }

        /// <summary>
        /// 개인 결과 문구 키.
        ///
        /// <para>
        /// <b>집주인은 <c>ThiefOutcomes</c> 에 없다</b> — 완전성 조건이 거절한다. 그래서
        /// 집주인은 공급된 <c>HomeownerWins</c> 를 그대로 옮긴다. 도둑인데 항목이 없거나
        /// <c>Undetermined</c> 면 빈 줄이다 — <b>없는 결과를 지어내지 않는다.</b>
        /// </para>
        /// </summary>
        private static string PersonalKey(in MatchParticipant self, in MatchResultSnapshot result)
        {
            if (self.Role != FinalRole.Thief)
            {
                return result.HomeownerWins
                    ? ResultScreenTextKeys.PersonalHomeownerWin
                    : ResultScreenTextKeys.PersonalHomeownerLose;
            }

            var outcomes = result.ThiefOutcomes;
            for (int i = 0; i < outcomes.Count; i++)
            {
                if (outcomes[i].Id == self.Id) { return OutcomeKey(outcomes[i].Outcome); }
            }
            return string.Empty;
        }

        /// <summary>빈 문구는 건너뛴다 — 한쪽이 없다고 가운뎃점만 남지 않게 한다.</summary>
        private static string Join(string first, string second)
        {
            if (first.Length == 0) { return second; }
            if (second.Length == 0) { return first; }
            return first + " · " + second;
        }

        private static string OutcomeKey(PersonalOutcome outcome)
        {
            switch (outcome)
            {
                case PersonalOutcome.Victory: return ResultScreenTextKeys.PersonalVictory;
                case PersonalOutcome.Escaped: return ResultScreenTextKeys.PersonalEscaped;
                case PersonalOutcome.Arrested: return ResultScreenTextKeys.PersonalArrested;
                case PersonalOutcome.Disconnected: return ResultScreenTextKeys.PersonalDisconnected;
                default: return string.Empty;        // Undetermined 는 게시되지 않는다
            }
        }

        private static string ReasonKey(MatchEndReason reason)
        {
            switch (reason)
            {
                case MatchEndReason.EscapeRoutesExhausted: return ResultScreenTextKeys.ReasonEscapeRoutesExhausted;
                case MatchEndReason.AllThievesRestrained: return ResultScreenTextKeys.ReasonAllThievesRestrained;
                case MatchEndReason.AllOutcomesSettled: return ResultScreenTextKeys.ReasonAllOutcomesSettled;
                case MatchEndReason.PoliceArrived: return ResultScreenTextKeys.ReasonPoliceArrived;
                default: return string.Empty;        // None 은 완전성 조건이 거절한다
            }
        }

        private static bool TryFindSelf(IReadOnlyList<MatchParticipant> roster, out MatchParticipant self)
        {
            self = default;
            if (roster == null) { return false; }
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].IsSelf) { self = roster[i]; return true; }
            }
            return false;
        }

        private void Publish(ResultScreenSnapshot next)
        {
            next.ConfirmOpen = _confirmOpen && next.IsShown;
            if (Same(CurrentSnapshot, next)) { return; }
            CurrentSnapshot = next;
            Changed?.Invoke();
        }

        private static bool Same(ResultScreenSnapshot a, ResultScreenSnapshot b)
            => a != null && b != null
               && a.IsShown == b.IsShown && a.Outcome == b.Outcome && a.Reason == b.Reason
               && a.Nickname == b.Nickname && a.PersonalOutcome == b.PersonalOutcome
               && a.IsThief == b.IsThief && a.IsHost == b.IsHost
               && a.HasStatistics == b.HasStatistics && a.RestraintCount == b.RestraintCount
               && a.RescueCount == b.RescueCount && a.RestrainedAtEnd == b.RestrainedAtEnd
               && a.CanReturnParty == b.CanReturnParty && a.CanLeave == b.CanLeave
               && a.ConfirmOpen == b.ConfirmOpen
               && a.HasResult == b.HasResult && a.FailureText == b.FailureText
               && a.FailureDetail == b.FailureDetail;

        /// <summary>문구가 없으면 빈 문자열이다. <b>키를 화면에 내보이지 않는다.</b></summary>
        public string Format(string key, params object[] args)
        {
            string text = Text(key);
            if (text.Length == 0 || args == null || args.Length == 0) { return text; }
            return string.Format(text, args);
        }

        private string Text(string key)
        {
            if (string.IsNullOrEmpty(key)) { return string.Empty; }
            return _copy?.GetEntry(key)?.LocalizedValue ?? string.Empty;
        }

        // --- 다음 행동 (C8) ---

        /// <summary>
        /// 파티 전원을 로비로 되돌린다. <b>Host 만 부른다.</b>
        ///
        /// <para>
        /// 거짓이 와도 오류가 아니다 — 경기가 안 끝났거나 이미 보냈거나 갈 곳이 없는 경우다.
        /// <b>그 경우 보낸 것으로 표시하지 않는다.</b> 표시해 버리면 한 번 거절된 뒤로
        /// 버튼이 영영 죽는다. 연타는 공급 쪽 <c>_partyReturnInFlight</c> 가 막는다.
        /// </para>
        /// </summary>
        public void RequestPartyReturn()
        {
            if (_disposed || !CurrentSnapshot.CanReturnParty) { return; }
            if (_services.ReturnPartyToLobby()) { _returnSent = true; }
            Refresh();
        }

        /// <summary>확인창을 연다. <b>여는 것과 실행하는 것을 나눈다.</b></summary>
        public void OpenLeaveConfirm()
        {
            if (_disposed || !CurrentSnapshot.CanLeave || _confirmOpen) { return; }
            _confirmOpen = true;
            Refresh();
        }

        /// <summary>확인창을 닫는다. <b>안전 행동이라 아무것도 실행하지 않는다.</b></summary>
        public void CancelLeaveConfirm()
        {
            if (_disposed || !_confirmOpen) { return; }
            _confirmOpen = false;
            Refresh();
        }

        /// <summary>
        /// 세션을 떠난다. <b>전원 복귀와 다른 행동이다</b> — 파티를 떠나 메인 메뉴로 간다.
        ///
        /// <para>
        /// 확인창이 열려 있을 때만 통한다 — 진입 입력을 확정으로 재사용하지 않는다.
        /// </para>
        /// </summary>
        public void ConfirmLeave()
        {
            if (_disposed || !_confirmOpen || _leaveSent) { return; }
            _leaveSent = true;
            _confirmOpen = false;
            _services.RequestLeaveSession();
            Refresh();
        }

        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            _services.MatchResultSettled -= OnMatchChanged;
            _services.MatchResultClosed -= OnMatchChanged;
            _services.MatchResultPublishFailing -= OnFailing;
            CurrentSnapshot = new ResultScreenSnapshot();
            Changed?.Invoke();
            Changed = null;
        }
    }
}
