namespace GetOut.Network
{
    /// <summary>
    /// 확정된 경기 결과를 한 판분 보관하고, <b>언제 내줄지</b>를 판정한다.
    ///
    /// <para>
    /// <b>저장과 제공이 다른 시점에 끝난다.</b> 이것이 이 클래스가 있는 이유다 —
    /// 새 경기가 서는 순간 저장까지 비우면 <b>바꿔 넣을 값이 아직 없어 그 사이
    /// 조회가 빈손이 된다.</b> 그래서 저장은 다음 결과가 확정될 때까지 두고,
    /// 「현재 결과로 줄 수 있는가」만 따로 닫는다.
    /// </para>
    ///
    /// <para>
    /// <b>바깥 상태를 들고 있지 않다.</b> 세션이 있는지, 지금 경기 번호가 무엇인지는
    /// 부르는 쪽이 넘긴다 — 그래야 이 판정을 <b>값만 넣어 표로 시험할 수 있다.</b>
    /// </para>
    /// </summary>
    public sealed class MatchResultStore
    {
        private bool _hasSettled;
        private MatchResultSnapshot _settled;

        /// <summary>
        /// 지금이 결과를 현재 것으로 내줄 구간인가.
        ///
        /// <para>
        /// <b>경기마다 다시 열린다.</b> 「한 번 닫히면 다시 열리지 않는다」는
        /// <b>같은 경기 안에서의 이야기</b>다 — 지연 게시가 닫힌 구간을 되살리지
        /// 못한다는 뜻이지, 다음 경기에도 닫혀 있다는 뜻이 아니다.
        /// </para>
        /// </summary>
        private bool _provisionOpen;

        private bool _hasFailure;
        private MatchResultPublishFailure _failure;

        /// <summary>
        /// 마지막 게시가 완전성에 걸렸는가. <b>확정 캐시가 없을 때만 뜻이 있다.</b>
        ///
        /// <para>
        /// <b>이 값이 없으면 조회가 <c>Incomplete</c> 를 영영 못 낸다.</b> 확정이 없는
        /// 상태는 둘인데 — 아직 아무도 안 올렸거나, 올렸는데 완전성에 걸렸거나 —
        /// 이것을 기록하지 않으면 둘이 같은 <c>NotSettledYet</c> 으로 뭉친다.
        /// 그러면 화면은 「기다리면 나온다」와 「올라오는 것이 잘못됐다」를 구분할 수 없다.
        /// </para>
        ///
        /// <para>
        /// <b>확정 캐시가 생기면 뜻을 잃는다.</b> 「마지막 게시가 실패했다」가 멀쩡한
        /// 캐시를 조회 불가로 바꾸지 않기 때문에, 조회는 캐시를 먼저 본다.
        /// </para>
        /// </summary>
        private bool _lastPublishIncomplete;

        /// <summary>
        /// 이 제공 구간의 경기 번호. 걸리기 전에는 <see cref="MatchId.None"/>.
        ///
        /// <para>
        /// <b>제공이 열리는 순간에 이미 유효하다는 보장이 없다.</b> 번호는 경기 백엔드가
        /// 스폰될 때 찍히고 클라이언트에는 복제로 오므로, 여는 시점에 아직 안 왔을 수
        /// 있다. 그래서 <see cref="LatchProvisionMatchId"/> 로 <b>처음 읽히는 순간에
        /// 건다.</b>
        /// </para>
        /// </summary>
        private MatchId _provisionMatchId;

        /// <summary>보관 중인 결과가 있는가. <b>제공 가능 여부와는 별개다.</b></summary>
        public bool HasSettled => _hasSettled;

        /// <summary>
        /// 지금 화면에 내줄 실패가 서 있는가.
        ///
        /// <para>
        /// <b>이것은 런타임 상태다.</b> 무슨 일이 있었는지를 적는 진단 기록은 로그로만
        /// 남고 여기 실리지 않는다 — 같은 「남는다」가 둘을 가리키면 읽는 쪽이
        /// 「제공이 끝났는데 왜 아직 실패가 조회되나」를 묻게 된다.
        /// </para>
        /// </summary>
        public bool HasFailure => _hasFailure;

        /// <summary>보관 중인 결과의 경기 번호. 없으면 <see cref="MatchId.None"/>.</summary>
        public MatchId SettledMatchId => _hasSettled ? _settled.MatchId : MatchId.None;

        /// <summary>
        /// <b>이 제공 구간이 어느 경기의 것인가.</b> 확정 여부와 무관하다.
        ///
        /// <para>
        /// <b><see cref="SettledMatchId"/> 로 대신할 수 없다.</b> 저장은 경기가 바뀌어도
        /// 비우지 않으므로(<see cref="OnMatchBegan"/>), 이번 판이 한 번도 확정되지
        /// 않으면 그쪽은 <b>지난 판의 번호</b>를 들고 있다. 제공이 닫힐 때 그 값을 쓰면
        /// <b>남의 경기가 닫혔다는 알림</b>이 나간다.
        /// </para>
        ///
        /// <para>
        /// <b>닫을 때 현재 번호를 물어서도 안 된다.</b> 파티 로비 복귀는 경기 백엔드를
        /// 먼저 놓고 그다음에 씬 전환을 시작하므로, <b>닫는 순간에는 번호를 읽을 수
        /// 없는 것이 정상 경로</b>다. 그래서 열릴 때 걸어 두고 여기서 들고 있는다.
        /// </para>
        /// </summary>
        public MatchId ProvisionMatchId => _provisionMatchId;

        /// <summary>지금이 제공 구간인가.</summary>
        public bool IsProvisionOpen => _provisionOpen;

        /// <summary>
        /// 새 경기가 섰다. <b>제공을 다시 연다. 저장은 건드리지 않는다.</b>
        ///
        /// <para>
        /// 저장을 여기서 비우지 않는 이유가 9절 표의 핵심이다 — 새 경기가 서는 순간
        /// 비우면 <b>그 경기의 결과가 확정되기 전까지 조회가 빈손</b>이고, 그때는
        /// 「아직 안 나왔다」와 「지난 경기 것이다」를 구분할 수 없다. 남겨 두면
        /// 번호 대조로 <c>MatchChanged</c> 를 답할 수 있다.
        /// </para>
        /// </summary>
        /// <param name="matchId">
        /// 이 경기의 번호. <b>아직 안 읽혔으면 <see cref="MatchId.None"/> 을 넘겨도 된다</b> —
        /// <see cref="LatchProvisionMatchId"/> 가 나중에 건다.
        /// </param>
        public void OnMatchBegan(MatchId matchId)
        {
            _provisionOpen = true;

            // ⚠️ 조건 없이 덮는다. 지난 구간의 번호가 남으면 이번 판이 닫힐 때
            // 남의 번호가 나가고, 그것이 이 필드를 만든 이유였던 결함 그대로다.
            _provisionMatchId = matchId;

            // 지난 경기의 실패는 여기서 사라진다. 저장(확정 결과)과 달리 실패는
            // 남겨 둘 이유가 없다 — 「지난 경기가 실패했다」를 새 경기 화면에
            // 내줄 자리가 없고, 번호로 가리려 해도 조회하는 쪽이 그 번호를 모른다.
            ClearFailure();

            // 지난 경기의 불완전 게시도 같이 지운다. 남겨 두면 새 판이 시작하자마자
            // 조회가 Incomplete 를 내서, 아직 아무도 안 올린 상태를 「올라온 게 잘못됐다」로
            // 보여 준다.
            _lastPublishIncomplete = false;
        }

        /// <summary>
        /// 이 구간의 경기 번호를 <b>처음 읽히는 순간에 건다.</b>
        ///
        /// <para>
        /// <b>이미 걸렸으면 아무 일도 안 한다.</b> 한 구간의 번호는 하나이고, 나중에
        /// 다른 값이 보이면 그것은 <b>다음 경기</b>이지 이 구간의 정정이 아니다 —
        /// 덮으면 닫힐 때 다음 경기 번호가 나간다.
        /// </para>
        ///
        /// <para>
        /// <b>제공이 닫힌 뒤에는 걸지 않는다.</b> 닫힌 구간의 번호를 뒤늦게 바꾸면
        /// 이미 나간 알림과 저장된 값이 어긋난다.
        /// </para>
        /// </summary>
        /// <returns>이 호출이 실제로 걸었으면 <c>true</c>.</returns>
        public bool LatchProvisionMatchId(MatchId matchId)
        {
            if (_provisionOpen == false) { return false; }
            if (_provisionMatchId.IsValid) { return false; }
            if (matchId.IsValid == false) { return false; }

            _provisionMatchId = matchId;

            return true;
        }

        /// <summary>
        /// 제공을 닫는다. <b>같은 경기 안에서는 다시 열리지 않는다.</b>
        ///
        /// <para>
        /// 씬 전환이 시작되면 여기로 온다. <b>저장은 그대로 둔다</b> — 화면이 아직
        /// 떠 있을 수 있고, 그때 조회는 <c>ResultClosed</c> 로 답해야지 빈손이면 안 된다.
        /// </para>
        /// </summary>
        public void CloseProvision()
        {
            _provisionOpen = false;

            // ⚠️ _provisionMatchId 는 여기서 비우지 않는다. 부르는 쪽이 닫고 나서
            // 알림을 내므로, 여기서 지우면 실을 번호가 사라진다. 다음 경기의
            // OnMatchBegan 이 덮고, 세션이 끝나면 Clear 가 지운다.

            // 실패는 여기서 비운다. 내줄 구간이 아니고 다시 열리지도 않으므로
            // 들고 있을 이유가 없다 — 확정 결과와 다른 점이다. 그쪽은 ResultClosed
            // 라는 답을 내야 해서 남기지만, 실패는 조회가 그냥 false 다.
            ClearFailure();
        }

        /// <summary>
        /// 세션이 끝났다. <b>저장까지 비운다.</b> 돌아올 화면이 없다.
        /// </summary>
        public void Clear()
        {
            _hasSettled = false;
            _settled = default;
            _provisionOpen = false;
            _lastPublishIncomplete = false;
            _provisionMatchId = MatchId.None;

            ClearFailure();
        }

        /// <summary>
        /// 지속 실패를 세운다. <b>「언제 실패인가」는 부르는 쪽이 판정한다.</b>
        /// 여기는 그 판정을 받아 <b>언제까지 내주는가</b>를 답한다.
        ///
        /// <para>
        /// <b>다만 하나는 여기서 막는다 — 같은 경기의 확정 결과가 이미 있으면
        /// 실패를 세우지 않는다.</b> 결과가 올라온 판을 실패로 덮는 것은 어떤
        /// 이유로도 옳지 않고, <b>확정이 있는지는 이 클래스만 안다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>부르는 쪽 판정이 깨질 수 있어서 둔다 (S15P21E101-410).</b> 실패
        /// 시계는 국면이 종료로 바뀌는 전이에서 켜지는데, 조립기 게시가 그
        /// 알림보다 먼저 오면 <b>성공으로 멈춘 시계가 그 뒤에 다시 켜진다.</b>
        /// 그러면 확정 결과를 옆에 두고 5초 뒤 실패가 나간다.
        /// 켜는 쪽에도 가드를 걸어 두었지만, <b>한 자리만 믿지 않는다</b> —
        /// 켜는 자리는 늘어날 수 있고 판정하는 자리는 여기 하나다.
        /// </para>
        ///
        /// <para>
        /// <b>번호가 다르면 막지 않는다.</b> 지난 경기의 확정이 남아 있는 동안
        /// 이번 판이 실패하는 것은 정상이고, 그때는 실패가 서야 한다.
        /// </para>
        /// </summary>
        /// <returns>
        /// 실제로 세웠으면 <c>true</c>, 확정이 있어 막았으면 <c>false</c>.
        ///
        /// <para>
        /// <b>부르는 쪽은 이 값을 보고 알림을 낸다.</b> 여기서 막고도 알림이 나가면
        /// 저장소만 깨끗하고 화면에는 거짓 실패가 뜬다 — 사람 눈에 보이는 증상은
        /// 저장 상태가 아니라 알림 쪽이라, <b>막는 판정과 알리는 판정이 같아야 한다.</b>
        /// </para>
        /// </returns>
        public bool SetFailure(in MatchResultPublishFailure failure)
        {
            if (_hasSettled && _settled.MatchId == failure.MatchId) { return false; }

            _failure = failure;
            _hasFailure = true;

            return true;
        }

        /// <summary>
        /// 런타임 실패 상태를 비운다. <b>진단 기록은 로그에 남고 여기와 무관하다.</b>
        ///
        /// <para>
        /// 비우는 때는 넷이다 — 게시 성공 · 제공 종료 · 경기 변경 · 세션 종료.
        /// 넷 다 이 클래스 안에서 불린다.
        /// </para>
        /// </summary>
        public void ClearFailure()
        {
            _hasFailure = false;
            _failure = default;
        }

        /// <summary>
        /// 지금 화면에 내줄 실패를 답한다.
        ///
        /// <code>
        /// true    지금이 제공 구간이고, 이번 경기의 실패가 판정돼 있다
        /// false   제공이 닫혔다 · 경기가 바뀌었다 · 세션이 없다 · 실패가 없다
        /// </code>
        ///
        /// <para>
        /// <b>앞의 셋은 이미 <see cref="ClearFailure"/> 로 비워져 있다.</b> 그래도
        /// 여기서 다시 보는 것은, <b>비우는 자리를 하나라도 빠뜨렸을 때 조회가
        /// 옛 실패를 내주지 않게</b> 하기 위해서다 — 비우기는 사건마다 불러야 하고
        /// 그 사건을 놓치면 조용히 새지만, 이 검사는 매번 돈다.
        /// </para>
        /// </summary>
        public bool TryGetFailure(
            bool hasSession, MatchId currentMatchId, out MatchResultPublishFailure failure)
        {
            failure = default;

            if (_hasFailure == false) { return false; }
            if (hasSession == false) { return false; }
            if (_provisionOpen == false) { return false; }

            // 새 경기의 번호가 실제로 나타났을 때만 지난 것으로 본다 —
            // 번호를 못 읽는다는 사실만으로는 아니다. 확정 결과 조회와 같은 규칙이다.
            if (currentMatchId.IsValid && currentMatchId != _failure.MatchId) { return false; }

            failure = _failure;

            return true;
        }

        /// <summary>
        /// 확정 결과를 보관한다. <b>이미 있으면 덮는다</b> — 새 경기의 결과다.
        ///
        /// <para>
        /// <b>같은 경기의 재게시는 여기까지 오지 않는다.</b> 게시 경로가
        /// <c>AlreadySettled</c> 로 가르거나 「내용이 같으니 그대로 둔다」로 처리한다.
        /// </para>
        /// </summary>
        public void Settle(in MatchResultSnapshot snapshot)
        {
            _settled = snapshot;
            _hasSettled = true;

            // 확정이 생겼으니 「마지막 게시가 걸렸다」는 뜻을 잃는다. 안 지우면 이 캐시가
            // 어떤 이유로 비워졌을 때 옛 실패가 되살아난다.
            _lastPublishIncomplete = false;

            // 늦게라도 성공했으면 실패는 사라진다. 화면은 결과로 대체된다.
            ClearFailure();
        }

        /// <summary>
        /// 보관 중인 결과와 <paramref name="candidate"/> 의 내용이 같은가.
        ///
        /// <para>
        /// <b>같으면 재게시를 받아들이되 아무것도 바꾸지 않는다.</b> 다르면
        /// <c>AlreadySettled</c> 로 거절하고 최초 확정을 지킨다 —
        /// <b>확정된 값만 올라와야 하는데 달라졌다는 것 자체가 신호</b>라, 조용히
        /// 버리지 않고 로그로 남긴다.
        /// </para>
        ///
        /// <para>
        /// 비교 기준은 경기 번호 · 종료 사유 · 집주인 승패 · 명부 · 도둑 결과 · 제공된 통계 전부다.
        /// </para>
        /// </summary>
        public bool SettledEquals(in MatchResultSnapshot candidate)
        {
            if (_hasSettled == false) { return false; }

            if (_settled.MatchId != candidate.MatchId) { return false; }
            if (_settled.EndReason != candidate.EndReason) { return false; }
            if (_settled.HomeownerWins != candidate.HomeownerWins) { return false; }
            if (!SameStatistics(_settled.RestraintStatistics, candidate.RestraintStatistics)) { return false; }

            if (_settled.Participants.Count != candidate.Participants.Count) { return false; }
            if (_settled.ThiefOutcomes.Count != candidate.ThiefOutcomes.Count) { return false; }

            for (var i = 0; i < _settled.Participants.Count; i++)
            {
                var a = _settled.Participants[i];
                var b = candidate.Participants[i];

                // IsSelf 는 비교하지 않는다 — 피어마다 다른 값이라 여기 넣으면
                // 같은 내용도 보는 쪽에 따라 다르다고 판정된다.
                if (a.Id != b.Id) { return false; }
                if (a.IsHost != b.IsHost) { return false; }
                if (a.Role != b.Role) { return false; }
                if (a.DisplayName != b.DisplayName) { return false; }
            }

            for (var i = 0; i < _settled.ThiefOutcomes.Count; i++)
            {
                var a = _settled.ThiefOutcomes[i];
                var b = candidate.ThiefOutcomes[i];

                if (a.Id != b.Id) { return false; }
                if (a.Outcome != b.Outcome) { return false; }
            }

            return true;
        }

        private static bool SameStatistics(MatchRestraintStatistics a, MatchRestraintStatistics b)
        {
            if (ReferenceEquals(a, b)) { return true; }
            if (a == null || b == null || a.HomeownerRestrainCount != b.HomeownerRestrainCount
                || a.Thieves.Count != b.Thieves.Count) { return false; }
            for (int i = 0; i < a.Thieves.Count; i++)
            {
                var left = a.Thieves[i];
                var right = b.Thieves[i];
                if (left.Id != right.Id || left.RestrainedCount != right.RestrainedCount
                    || left.RescueCount != right.RescueCount || left.RestrainedAtEnd != right.RestrainedAtEnd) { return false; }
            }
            return true;
        }

        /// <summary>
        /// 올라온 게시를 받아들일지 판정한다. <b>거절 우선순위가 여기 한 곳에 있다.</b>
        ///
        /// <code>
        /// NoSession  &gt;  ProvisionClosed  &gt;  MatchIdMismatch  &gt;  NotRegistered
        ///            &gt;  MatchIdNotSet   &gt;  Incomplete       &gt;  AlreadySettled
        /// </code>
        ///
        /// <para>
        /// <b>마지막 둘의 앞뒤는 계약 5절과 같다.</b> 계약이 처음에는
        /// <c>AlreadySettled</c> 를 앞에 뒀다가 같은 문서 8절 표와 어긋나는 것이
        /// 드러나 2026-09-14 에 고쳤고, 이 구현이 고친 쪽이다.
        /// 아래 해당 검사 자리에 이유를 적어 뒀다.
        /// </para>
        ///
        /// <para>
        /// <b>중단 사유가 앞에 온다.</b> 제공이 닫히면 핸들도 무효가 되어
        /// <c>NotRegistered</c> 와 <c>ProvisionClosed</c> 가 같이 성립하는데,
        /// 「NotRegistered 면 재등록」을 그대로 따르면 <b>닫힌 구간에서 등록을 반복한다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>순서를 표로 따로 두지 않는다.</b> 아래 검사 순서가 곧 규칙이고,
        /// 고정하는 것은 테스트 몫이다.
        /// </para>
        ///
        /// <para>
        /// <b>여기서 저장하지 않는다.</b> 판정과 저장을 가른 것은, 부르는 쪽이 알림을
        /// 낼 시점을 정해야 하기 때문이다 — 저장 전에 알리면 구독자가 되물었을 때
        /// 아직 없는 결과를 본다.
        /// </para>
        /// </summary>
        /// <param name="handleIsActive">부른 핸들이 지금 등록된 그것인가.</param>
        /// <param name="isNewSettlement">
        /// <c>true</c> 를 돌려줄 때만 뜻이 있다. <b>동일 내용 재게시면 <c>false</c></b> —
        /// 받아들이되 캐시도 알림도 건드리지 않는다.
        /// </param>
        /// <param name="incompleteDetail">
        /// <c>Incomplete</c> 일 때 무엇이 모자랐는지. <b>로그 전용</b>이다.
        /// </param>
        public bool EvaluatePublish(
            bool hasSession,
            bool handleIsActive,
            MatchId currentMatchId,
            in MatchResultSnapshot snapshot,
            out MatchResultRejected rejection,
            out bool isNewSettlement,
            out string incompleteDetail)
        {
            isNewSettlement = false;
            incompleteDetail = string.Empty;

            if (hasSession == false)
            {
                rejection = MatchResultRejected.NoSession;
                return false;
            }

            if (_provisionOpen == false)
            {
                rejection = MatchResultRejected.ProvisionClosed;
                return false;
            }

            // 현재 번호를 못 읽는 경우에는 대조를 건너뛴다. 「못 읽는다」와
            // 「다른 경기다」는 다르고, 앞엣것을 뒤엣것으로 처리하면 결과 표시 중에
            // 원천이 사라진 판의 지연 게시가 전부 Mismatch 가 된다.
            if (currentMatchId.IsValid
                && snapshot.MatchId.IsValid
                && snapshot.MatchId != currentMatchId)
            {
                rejection = MatchResultRejected.MatchIdMismatch;
                return false;
            }

            if (handleIsActive == false)
            {
                rejection = MatchResultRejected.NotRegistered;
                return false;
            }

            if (snapshot.MatchId.IsValid == false)
            {
                rejection = MatchResultRejected.MatchIdNotSet;
                return false;
            }

            // 완전성이 AlreadySettled 보다 앞이다. 계약 5절도 같은 순서다.
            //
            // 계약은 처음에 AlreadySettled 를 앞에 뒀는데, 같은 문서 8절의 재게시 표가
            // 「완전성에 걸린다 → Incomplete」로 가르고 있어 문서가 스스로 어긋나 있었다.
            // 2026-09-14 에 8절 쪽으로 계약을 고쳤고(UX/UI 가 검증 8 에서 그 동작을
            // 명시적으로 요청했다), 이 구현이 고친 쪽이다.
            //
            // 논리도 이쪽이다 — 불완전한 데이터는 내용 비교 자체가 뜻이 없다.
            // 확정된 것과 「다르다」고 답해 봐야, 다른 이유가 내용인지 빠진 항목인지
            // 구분되지 않는다. 5절 목록의 목적은 재등록 루프를 막는 것이고
            // (중단 사유를 앞에 둔다), 이 두 사유의 앞뒤는 그 목적과 무관하다.
            if (MatchResultCompleteness.IsComplete(snapshot, out incompleteDetail) == false)
            {
                // 조회가 Incomplete 를 낼 수 있게 남긴다. 이 자리에서 기록하지 않으면
                // 「아직 아무도 안 올렸다」와 「올렸는데 걸렸다」가 한 사유로 뭉친다.
                _lastPublishIncomplete = true;

                rejection = MatchResultRejected.Incomplete;
                return false;
            }

            if (_hasSettled && _settled.MatchId == snapshot.MatchId)
            {
                // 같은 내용이면 받아들이되 아무것도 바꾸지 않는다.
                if (SettledEquals(snapshot))
                {
                    rejection = default;
                    return true;
                }

                rejection = MatchResultRejected.AlreadySettled;
                return false;
            }

            rejection = default;
            isNewSettlement = true;

            return true;
        }

        /// <summary>
        /// 지금 화면에 내줄 결과를 답한다.
        ///
        /// <para>
        /// <b>판정 순서가 규칙이다.</b> 뒤로 갈수록 「덜 치명적인」 사유라, 앞엣것을
        /// 건너뛰면 화면이 더 나쁜 상태를 좋게 읽는다.
        /// </para>
        ///
        /// <code>
        /// NoSession  &gt;  NotSettledYet  &gt;  MatchChanged  &gt;  ResultClosed  →  반환
        /// </code>
        ///
        /// <para>
        /// <b><c>NotSettledYet</c> 의 자리는 계약 8절과 같다.</b> 계약이 처음에는 그것을
        /// 맨 뒤에 뒀는데, <b>확정이 없을 때 <c>ResultClosed</c> 를 내면 거짓말이 된다</b> —
        /// 그 사유의 뜻이 「확정은 있는데 현재 결과로 줄 구간이 아니다」라서, 받는 쪽은
        /// 「결과가 있었는데 지금 못 준다」로 읽는다. 실제로는 나온 적이 없다.
        /// 2026-09-14 에 계약을 고쳤고 이 구현이 고친 쪽이다.
        /// </para>
        ///
        /// <para>
        /// <b><c>MatchChanged</c> 가 <c>ResultClosed</c> 보다 앞인 것이 중요하다.</b>
        /// 새 경기가 선 뒤에도 제공이 닫혀 있을 수 있는데, 그때 <c>ResultClosed</c> 를
        /// 내면 화면은 「지난 경기 결과를 잠깐 못 주는 것」으로 읽는다 —
        /// 실제로는 <b>그 결과가 이미 남의 경기 것</b>이다.
        /// </para>
        ///
        /// <para>
        /// <b><c>Incomplete</c> 는 여기서 나오지 않는다.</b> 마지막 게시가 완전성에
        /// 걸렸다는 것은 <b>게시 경로의 사실</b>이고, 멀쩡한 캐시가 있으면 그것과
        /// 무관하게 캐시를 내줘야 한다. 캐시가 없을 때만 게시 경로가 그 사유를 얹는다.
        /// </para>
        /// </summary>
        /// <param name="hasSession">세션이 살아 있는가.</param>
        /// <param name="currentMatchId">
        /// 지금 경기 번호. <b>읽지 못하면 <see cref="MatchId.None"/> 을 넘긴다</b> —
        /// 그것은 「다른 경기다」가 아니다. 결과 표시 중에 원천이 사라지면 번호를
        /// 못 읽는데, 그때 <c>MatchChanged</c> 로 처리하면 <b>화면이 그 순간 빈손이 된다.</b>
        /// </param>
        public bool TryGetCurrent(
            bool hasSession,
            MatchId currentMatchId,
            out MatchResultSnapshot snapshot,
            out MatchResultUnavailableReason reason)
        {
            // default 가 아니라 Empty 다. 구조체 기본값은 생성자를 안 지나 목록이
            // null 이고, 받는 쪽이 실패 경로에서 Count 를 읽거나 로그에 찍으면 터진다.
            snapshot = MatchResultSnapshot.Empty;

            if (hasSession == false)
            {
                reason = MatchResultUnavailableReason.NoSession;
                return false;
            }

            // 여기가 「확정 캐시 부재」 분기다. 「현재 경기가 미확정이다」라는 넓은 조건이
            // 아니라, 내줄 캐시가 아예 없는 경우만 여기로 온다 — 지난 경기 캐시를 들고
            // 있으면 아래 MatchChanged 로 간다.
            if (_hasSettled == false)
            {
                // 그 안에서 둘로 나뉜다. 제공이 열려 있는데 마지막 게시가 완전성에
                // 걸렸으면 「올라오는 것이 잘못됐다」이고, 그 밖은 「아직 안 나왔다」다.
                //
                // 제공이 닫힌 뒤에는 Incomplete 를 내지 않는다 — 고칠 수 있는 구간이
                // 아니라서, 화면이 할 수 있는 일이 「기다린다」와 같아진다.
                reason = _provisionOpen && _lastPublishIncomplete
                    ? MatchResultUnavailableReason.Incomplete
                    : MatchResultUnavailableReason.NotSettledYet;

                return false;
            }

            // 새 경기의 번호가 실제로 나타났을 때만 지난 것으로 본다.
            // 번호를 못 읽는다는 사실만으로는 아니다 — 위 currentMatchId 주석 참고.
            if (currentMatchId.IsValid && currentMatchId != _settled.MatchId)
            {
                reason = MatchResultUnavailableReason.MatchChanged;
                return false;
            }

            if (_provisionOpen == false)
            {
                reason = MatchResultUnavailableReason.ResultClosed;
                return false;
            }

            snapshot = _settled;
            reason = default;

            return true;
        }
    }
}
