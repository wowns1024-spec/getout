using System.Collections.Generic;
using Fusion;
using UnityEngine;
using GetOut.Core;

namespace GetOut.Interaction.Network
{
    // 종료 판정 어댑터 — 씬에 하나. 판정은 전부 코어(MatchResolution)가 하고, 여기는
    // 각 사건의 입구와 종료 상태 복제만 맡는다.
    //
    // 탈출 확정은 언제나 ① 개인 결과 확정 → ② 탈출로 소진 마킹 → ③ 종료 판정이
    // 한 호출 안에서 원자적으로 끝난다 — 그 순서는 코어의 Resolve* 안에 있고, 어댑터는
    // 순서를 다시 만들지 않는다(만들면 순서 계약이 두 곳이 된다).
    public sealed class NetworkMatchAuthority : NetworkBehaviour, IMatchResultSource, IMatchRestraintStatisticsSource
    {
        [SerializeField] private InteractionLedgerContext _context;

        // "탈출 완료 즉시 해당 캐릭터의 네트워크 월드 오브젝트를 제거한다"(GAME_RULES 193행).
        // 관전 카메라(UI·Player)가 아직 없으면 탈출한 본인 화면이 빈다 — 그때 임시로 끌 수 있는 문이다. 규칙값은 참.
        [SerializeField] private bool _removeAvatarOnEscape = true;

        private ChangeDetector _changeDetector;

        // 복제 상태 — 클라이언트 표시용(종료 연출·정산 진입).
        [Networked] public byte EndReasonState { get; private set; }
        [Networked] public NetworkBool HomeownerWins { get; private set; }

        public MatchEndReason EndReason => (MatchEndReason)EndReasonState;

        // 결과 조립(IMatchResultSource)이 읽는 승패 — 복제 값 그대로다.
        public bool HomeownerWon => HomeownerWins;

        // 배우별 복제 — 결과 화면용(개인 결과·속박 통계). 색인은 도둑 명부 순서(코어와 동일)이고
        // 값은 Host 장부의 사본이다. 판정과 집계는 전부 코어가 하고 여기는 옮겨 적기만 한다.
        // "정확히 5인 시작"이라 도둑은 최대 4명 — 명부가 더 길면 앞 4명만 복제하고 경고한다.
        public const int MaxThieves = 4;

        [Networked, Capacity(MaxThieves)] private NetworkArray<int> ThiefActorIds { get; }         // 0 = 빈 칸
        [Networked, Capacity(MaxThieves)] private NetworkArray<byte> OutcomeStates { get; }
        [Networked, Capacity(MaxThieves)] private NetworkArray<byte> RestrainedCounts { get; }
        [Networked, Capacity(MaxThieves)] private NetworkArray<byte> RescueCounts { get; }
        [Networked, Capacity(MaxThieves)] private NetworkArray<NetworkBool> RestrainedAtEnd { get; }
        [Networked] private byte ThiefCountState { get; set; }
        // 케이블타이는 집주인만 쓰므로 속박 확정 총합이 곧 집주인의 속박 성공 횟수다.
        [Networked] public byte HomeownerRestrainCount { get; private set; }
        int IMatchRestraintStatisticsSource.HomeownerRestrainCount => HomeownerRestrainCount;

        // 경기 번호 — 명부가 선 순간의 경기 번호를 Network 의 복제용 int 로 명부 옆에 복제한다.
        // 0 = 미설정(복제 기본값). 결과를 읽는 쪽이 "이 명부·결과가 어느 경기의 것인가"를 물을 값이다.
        //
        // 단계가 둘이다. Host 는 명부를 세우면서 그 시점의 번호를 같이 복제하고(여기), 각 피어는
        // 복제돼 온 그 번호를 읽어 결과를 조립한다 — 조립 때 현재 번호를 다시 묻지 않는다.
        // 현재 번호를 가져와 옛 결과에 붙이면 "다른 경기의 데이터에 번호가 붙는" 상태로 되돌아간다.
        //
        // 번호가 아직 없으면(백엔드보다 명부가 먼저 선 틱) 찍지 않고 보류로 들고 있다가 매 틱 다시
        // 본다. 보류의 정체·취소 규칙은 MatchIdStamp 에 있다 — 옛 명부에 새 번호가, 새 명부에
        // 옛 번호가 붙지 않는다.
        [Networked] private int MatchIdState { get; set; }

        // Host 로컬 — 보류와 그 표. 복제하지 않는다(Host 안에서만 쓰는 값).
        private readonly MatchIdStamp _matchIdStamp = new MatchIdStamp();
        private int _matchIdTag;

        public int ThiefCount => ThiefCountState;

        // 결과에 붙은 경기 번호(복제용 int). 거짓 = 아직 안 찍혔다 — 번호를 기다리는 중이거나,
        // 번호 없이 끝난 판이다. 읽는 쪽은 Network 의 MatchId.FromNetworkValue 로 되돌린다.
        public bool TryGetMatchId(out int networkValue)
        {
            networkValue = MatchIdState;
            return networkValue != MatchIdStamp.NotSet;
        }

        // 명부 열거 — 색인 순서가 코어 명부 순서다.
        public bool TryGetThiefActorId(int index, out int actorId)
        {
            if (index < 0 || index >= ThiefCountState)
            {
                actorId = 0;
                return false;
            }
            actorId = ThiefActorIds.Get(index);
            return true;
        }

        // 거짓 = 명부에 없는 배우(집주인 포함) 또는 아직 명부가 오지 않음.
        public bool TryGetOutcome(int actorId, out PersonalOutcome outcome)
        {
            if (!TryFindIndex(actorId, out int index))
            {
                outcome = PersonalOutcome.Undetermined;
                return false;
            }
            outcome = (PersonalOutcome)OutcomeStates.Get(index);
            return true;
        }

        // 도둑 한 명의 속박 통계 셋. 종료 시 속박 여부는 종료 전에는 언제나 거짓이다.
        public bool TryGetRestraintStatistics(int actorId, out int restrainedCount, out int rescueCount, out bool restrainedAtEnd)
        {
            if (!TryFindIndex(actorId, out int index))
            {
                restrainedCount = 0;
                rescueCount = 0;
                restrainedAtEnd = false;
                return false;
            }
            restrainedCount = RestrainedCounts.Get(index);
            rescueCount = RescueCounts.Get(index);
            restrainedAtEnd = RestrainedAtEnd.Get(index);
            return true;
        }

        private bool TryFindIndex(int actorId, out int index)
        {
            for (int i = 0; i < ThiefCountState; i++)
            {
                if (ThiefActorIds.Get(i) == actorId)
                {
                    index = i;
                    return true;
                }
            }
            index = -1;
            return false;
        }

        // 판이 시작돼 판정 장부가 서 있는가 — 미배선(단독 검증 씬)이면 각 어댑터는
        // 기존 동작을 유지한다.
        public bool IsMatchReady => _context != null && _context.Match != null;

        // 모든 피어가 컨텍스트에 자기를 등록한다 — 관전 술어(클라이언트 UI가 부른다)가 복제된
        // 개인 결과를 여기서 읽기 때문. Host 전용 입구는 각 메서드가 HasStateAuthority로 거른다.
        public override void Spawned()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[NetworkMatchAuthority] 장부 컨텍스트가 씬에 없다 — 종료 판정이 배선되지 않는다");
                return;
            }
            _context.MatchAuthority = this;
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        // 씬이 바뀐다 — 번호 보류를 닫는다. 이 어댑터는 경기 씬의 것이라 다음 경기의 번호가
        // 이 명부에 붙을 길을 여기서 끊는다(찍힌 값은 그대로다).
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _matchIdStamp.Cancel();
            MatchOutcomeFeed.Clear(gameObject.scene.handle);
        }

        // 개인 결과 복제가 바뀌면(탈출·체포·이탈·명부 도착) 관전 대상 집합이 달라졌을 수 있다 —
        // 누가 바뀌었는지는 싣지 않는다(받는 쪽이 명부를 다시 거른다 — Network 216 계약).
        public override void Render()
        {
            PublishLocalOutcome();
            if (_changeDetector == null || _context == null)
            {
                return;
            }
            foreach (string change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(OutcomeStates) || change == nameof(ThiefCountState) || change == nameof(ThiefActorIds))
                {
                    _context.NotifySpectatorTargetsChanged();
                    return;
                }
            }
        }

        // 내 배우의 개인 결과를 UI 가 읽는 자리로 흘린다(모든 피어, 매 프레임). 관전 진입(탈출·체포 확정)이 이걸 읽는다.
        //
        // 정본(MatchResolution)은 Host 에만 있고 복제 사본(TryGetOutcome)은 Fusion 층이라 UI 가 못 닿는다 — 그래서
        // 값을 접어 순수 어셈블리로 낸다(SafeMinigameFeed 와 같은 문법). 명부가 오기 전에는 IsRosterReady 가 거짓이고,
        // 집주인은 명부 밖이라 IsThief 가 거짓이다. 이 어댑터는 씬에 하나라 다른 발행자와 다투지 않는다.
        private void PublishLocalOutcome()
        {
            if (Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                return;
            }
            bool rosterReady = ThiefCountState > 0;
            PersonalOutcome outcome = PersonalOutcome.Undetermined;
            bool isThief = rosterReady && TryGetOutcome(ActorIds.From(Runner.LocalPlayer), out outcome);
            MatchOutcomeFeed.Publish(gameObject.scene.handle, new MatchOutcomeState(
                rosterReady, isThief, outcome, EndReason, HomeownerWon));
        }

        // 경기 시작 입구 — 국면 전환(본게임 개시) 배선이 도둑 명부와 함께 부른다.
        // "미확정이 곧 맵에 남은 도둑의 정의"라 명부는 확정 역할 기준이다.
        public void HostInitializeMatch(IReadOnlyList<int> thiefActorIds)
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            _context.InitializeMatch(thiefActorIds);
            // 명부가 섰다 — 그 시점의 경기 번호를 같은 자리에서 찍는다. InitializeMatch 가 던지면
            // 여기 오지 않으므로(도둑 0명 전례) 명부 없는 판에 번호가 붙지 않는다. 번호가 아직 없으면
            // 보류로 두고 FixedUpdateNetwork 가 매 틱 다시 본다. 다시 초기화가 돌면 옛 보류는 표가
            // 낡아 버려진다.
            _matchIdTag = _matchIdStamp.BeginRoster();
            MatchIdState = MatchIdStamp.NotSet;
            HostTryStampMatchId();
            SyncEndState();
        }

        // 번호 공급자를 본다 — 있으면 지금 명부의 표로 찍고 복제한다. 공급자가 없는 씬(단독 검증·
        // [테스트전용] 자체 시계)은 번호가 올 곳이 없으니 보류를 닫는다.
        private void HostTryStampMatchId()
        {
            IMatchPhaseBridge bridge = _context.MatchPhaseBridge;
            if (bridge == null)
            {
                _matchIdStamp.Cancel();
                return;
            }
            if (bridge.TryGetCurrentMatchId(out int networkValue) && _matchIdStamp.TryStamp(_matchIdTag, networkValue))
            {
                MatchIdState = networkValue;
            }
        }

        // 하수구 탈출 확정 — Settled가 거짓이면 이미 확정된 도둑의 완료 통보였다는 뜻이고,
        // 호출한 어댑터는 하수구를 소모하지 않는다.
        public EscapeResolution HostResolveSewerEscape(int escapedActorId)
        {
            if (!HasStateAuthority || !IsMatchReady || _context.Match.IsEnded)
            {
                // 종료 뒤의 완료 통보(같은 틱 경쟁·시계 되감기)는 코어가 순서 위반으로 던진다 — 어댑터가 거른다.
                // FixedUpdateNetwork 안에서 던지면 홀드 어댑터가 Completed 상태로 굳어 다시는 안 풀린다(플레이 실측 2026-09-06).
                return default;
            }
            EscapeResolution resolution = _context.Match.ResolveSewerEscape(escapedActorId);
            AfterResolution();
            // 하수구는 즉시 — 구멍으로 내려간 사람이 사라진 뒤에 뚜껑이 닫힌다(SewerLidView가 1.5초 뒤 닫는다).
            HostRemoveEscapedAvatar(escapedActorId, 0f);
            return resolution;
        }

        // 자동차 출발 확정 — 탑승자 반출(TryExtractCarriedByAny 수렴)·개인 결과·종료 판정이
        // 코어 한 호출 안이다. "출발은 되돌릴 수 없다".
        public EscapeResolution HostResolveCarDeparture(IReadOnlyList<int> departedOccupants)
        {
            if (!HasStateAuthority || !IsMatchReady || _context.Match.IsEnded)
            {
                return default; // 위와 같은 이유 — 종료 뒤 출발 완료는 거른다
            }
            EscapeResolution resolution = _context.Match.ResolveCarDeparture(departedOccupants);
            AfterResolution();
            // 출발한 좌석 전원이 같은 결과를 받는다 — 한 명씩, 다만 주행 연출이 끝난 뒤에 몸을 내린다.
            // 좌석 앵커가 차 뿌리 아래라 탑승자는 차와 함께 떠나야 한다 — 즉시 내리면 빈 차가 떠난다.
            float delay = DepartureViewSeconds();
            for (int i = 0; i < departedOccupants.Count; i++)
            {
                HostRemoveEscapedAvatar(departedOccupants[i], delay);
            }
            return resolution;
        }

        // 탈출자의 몸을 내린다 — "탈출 완료 즉시 해당 캐릭터의 네트워크 월드 오브젝트를 제거하여 게임 공간의
        // 시각·충돌·전투·상호작용 대상에서 제외한다"(GAME_RULES 193~194행). 접속·PlayerRef·참가자 명부·
        // 개인 결과·경기 통계는 그대로다 — 탈출자는 아바타 없는 관전자로 남는다.
        //
        // <b>Network의 PlayerSpawner.Despawn이 아니라 Runner.Despawn을 부른다.</b> 스포너의 것은 자리 배정과
        // "이미 세웠다" 표시까지 지워서 같은 판에 다시 스폰될 길을 연다 — 규칙은 반대다("같은 경기 안에서 다시
        // 스폰하지 않는다"). 표시를 남긴 채 몸만 내리면 스포너의 재스폰 경로(입장·씬 로드 완료)가 스스로 건너뛰고,
        // 다음 경기에서 씬이 다시 열릴 때는 스포너가 표시를 비우므로 정상 생성된다(GAME_RULES 196행 — 차단은
        // 현재 경기 범위에만 유지하고 복귀·다음 경기에서 푼다).
        //
        // <b>이 차단은 전제 셋 위에 서 있다.</b> 목록과 처방은 Network의 PlayerSpawner._requested 필드
        // 주석에 한 번만 둔다 — 여기 사본을 두면 둘이 갈린다(Network 요청 2026-09-09). 그쪽을 볼 것.
        // 셋을 요약하면 「경기 중 씬 재로드 없음 · 진행 중 경기 재참가 불가 · Host 이전 없음」이고,
        // 앞의 둘은 「언제 지워지나」 셋째는 「어디에 있나」다(그 표시는 Host 프로세스의 로컬 집합이다).
        //
        // 우리가 알아야 하는 것은 하나다: <b>전제가 깨지면 스포너의 표시에 기대지 말고 차단을 여기서
        // 개인 결과로 다시 판단해야 한다.</b> 그 값은 이미 우리가 들고 있다(TryGetOutcome).
        //
        // 결과가 탈출(Victory·Escaped)인 배우만 내린다 — 체포·이탈은 몸을 내리는 사건이 아니다(체포된 도둑은
        // 맵에 남고, 이탈자는 이미 스포너가 걷었다). 명부 밖(집주인)은 TryGetOutcome이 거짓으로 막는다.
        //
        // 시점: 하수구는 즉시, 자동차는 <b>주행 연출이 끝난 뒤</b>(EscapeCarDepartureView.DepartSeconds, 기본 4초).
        // 탑승자는 좌석 앵커를 통해 차 뿌리 아래에 붙어 함께 떠나므로 즉시 내리면 빈 차가 떠나는 그림이 된다
        // (사용자 지적 2026-09-07). 판정에서 빠지는 것은 이 지연과 무관하다 — 개인 결과는 출발 확정 순간
        // 이미 확정됐고(미확정 집합에서 빠진다) 좌석도 "떠난 탑승자"로 넘어갔다. 그 사이 차는 30m 넘게 멀어진다.
        private void HostRemoveEscapedAvatar(int actorId, float delaySeconds)
        {
            if (!_removeAvatarOnEscape || Runner == null)
            {
                return;
            }
            if (delaySeconds > 0f)
            {
                SchedulePendingRemoval(actorId, Runner.Tick + Mathf.CeilToInt(delaySeconds / Runner.DeltaTime));
                return;
            }
            if (!TryGetOutcome(actorId, out PersonalOutcome outcome)
                || (outcome != PersonalOutcome.Escaped && outcome != PersonalOutcome.Victory))
            {
                return;
            }
            if (!Runner.TryGetPlayerObject(PlayerRef.FromRaw(actorId), out NetworkObject avatar) || avatar == null)
            {
                return; // 이미 없다 — 이탈·중복 통보
            }
            Runner.Despawn(avatar);
            // 관전 대상 집합이 달라졌다. 개인 결과 복제 변경으로도 알리지만(Render), 몸이 사라진 것 자체는
            // 이 어댑터의 복제값이 아니라 알림이 안 나간다 — 여기서 한 번 더 민다(받는 쪽이 다시 거른다).
            _context.NotifySpectatorTargetsChanged();
        }

        // 미룬 제거 — (배우, 내릴 틱). Host 전용이라 복제하지 않는다. 연출 시간이 지나면 FixedUpdateNetwork가 내린다.
        private readonly List<(int ActorId, int DueTick)> _pendingAvatarRemovals = new List<(int, int)>();

        private void SchedulePendingRemoval(int actorId, int dueTick)
        {
            for (int i = 0; i < _pendingAvatarRemovals.Count; i++)
            {
                if (_pendingAvatarRemovals[i].ActorId == actorId)
                {
                    return; // 같은 배우의 중복 예약(같은 틱 경쟁) — 먼저 잡힌 시각을 쓴다
                }
            }
            _pendingAvatarRemovals.Add((actorId, dueTick));
        }

        // 자동차 출발 연출 길이 — 뷰가 정본이다(값이 두 곳이면 차와 사람이 따로 사라진다). 뷰가 없으면 즉시.
        private float DepartureViewSeconds()
        {
            NetworkCarAuthority car = _context != null ? _context.CarAuthority : null;
            EscapeCarDepartureView view = car != null ? car.GetComponent<EscapeCarDepartureView>() : null;
            return view != null ? view.DepartSeconds : 0f;
        }

        // 미룬 제거만 처리한다 — 판정은 전부 사건 입구(Resolve*)에서 끝나고 여기서는 시각 정리뿐이다.
        // 경기가 끝난 뒤에도 남은 예약은 그대로 내린다(차는 이미 떠났고 몸만 남아 있으면 안 된다).
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            // 명부가 번호보다 먼저 선 판 — 번호가 올 때까지 매 틱 본다(찍히거나 닫히면 멈춘다).
            if (_matchIdStamp.IsPending)
            {
                HostTryStampMatchId();
            }
            if (_pendingAvatarRemovals.Count == 0)
            {
                return;
            }
            for (int i = _pendingAvatarRemovals.Count - 1; i >= 0; i--)
            {
                if (Runner.Tick < _pendingAvatarRemovals[i].DueTick)
                {
                    continue;
                }
                int actorId = _pendingAvatarRemovals[i].ActorId;
                _pendingAvatarRemovals.RemoveAt(i);
                HostRemoveEscapedAvatar(actorId, 0f);
            }
        }

        // 속박 적용·해제 직후 합류 — "남은 도둑 전원이 속박되면 즉시 종료".
        public void HostEvaluateEnd()
        {
            if (!HasStateAuthority || !IsMatchReady)
            {
                return;
            }
            _context.Match.EvaluateEnd();
            SyncEndState();
        }

        // 6분 정각 — 호출 주체는 경기 타이머의 주인(J1 [Networked] 타이머).
        // 같은 틱이면 탈출 확정이 먼저라는 순서는 호출자가 지킨다(정각 완료는 성공).
        public MatchEndReason HostResolvePoliceArrival()
        {
            if (!HasStateAuthority || !IsMatchReady)
            {
                return MatchEndReason.None;
            }
            MatchEndReason reason = _context.Match.ResolvePoliceArrival();
            AfterResolution();
            return reason;
        }

        // 연결 해제 정리 — 합의 순서(08-28): 홀드 취소 → 좌석 해제 → 판정. 홀드 예약은
        // 스냅샷 실패(아바타 부재→거리 무한대)로, 금고 권한은 코어 자가 회수로 스스로
        // 풀리므로 여기서 직접 걷을 것은 좌석·함정 지점 잠금·장비 드롭이다.
        public MatchEndReason HostHandlePlayerLeft(PlayerRef player, Vector3 lastPosition)
        {
            return HandlePlayerLeft(player, hasLastPosition: true, lastPosition);
        }

        // 위치 없는 이탈 — 이탈자 오브젝트가 이미 사라져 마지막 위치를 읽지 못한 경우의
        // 입구. 장비는 드롭 대신 소멸한다(원점에 실물을 쏟지 않는다). 그 외 정리는 동일.
        public MatchEndReason HostHandlePlayerLeft(PlayerRef player)
        {
            return HandlePlayerLeft(player, hasLastPosition: false, default);
        }

        private MatchEndReason HandlePlayerLeft(PlayerRef player, bool hasLastPosition, Vector3 lastPosition)
        {
            if (!HasStateAuthority || _context == null)
            {
                return MatchEndReason.None;
            }
            int actorId = ActorIds.From(player);
            if (_context.CarSeats.Disembark(actorId) && _context.CarAuthority != null)
            {
                // 장부만 비우면 좌석 복제값이 이탈자를 계속 태우고 있다.
                _context.CarAuthority.HostSyncSeatState();
            }
            _context.TrapSiteSource.ReleaseSite(actorId);
            if (_context.EquipmentManager != null)
            {
                if (hasLastPosition)
                {
                    _context.EquipmentManager.HostRemoveActor(player, lastPosition);
                }
                else
                {
                    _context.EquipmentManager.HostRemoveActor(player);
                }
            }
            if (!IsMatchReady)
            {
                return MatchEndReason.None;
            }
            MatchEndReason reason = _context.Match.ResolveDisconnect(actorId);
            AfterResolution();
            return reason;
        }

        private void AfterResolution()
        {
            SyncEndState();
            // 반출·강제 드롭 등 장부를 직접 지나간 돈보따리 변경을 실물 복제에 반영.
            if (_context.MoneyBagAuthority != null)
            {
                _context.MoneyBagAuthority.HostSyncReplicatedState();
            }
        }

        // 장부 → 복제 옮겨 적기. 판정 직후와 속박 전환 직후(HostEvaluateEnd)에 호출되므로
        // 개인 결과와 속박 통계가 같은 자리에서 함께 갱신된다.
        private void SyncEndState()
        {
            if (_context.Match == null)
            {
                return;
            }
            EndReasonState = (byte)_context.Match.EndReason;
            HomeownerWins = _context.Match.IsEnded && _context.Match.HomeownerWins;
            SyncPerActorState();
            // 조기 종료(탈출로 소진·전원 속박·전원 확정)는 여기서만 나므로 국면 주인에게
            // 통보한다 — 시간으로는 알 수 없는 전이다. 이미 종료 국면이면 멱등(거짓).
            if (_context.Match.IsEnded && _context.MatchPhaseBridge != null)
            {
                _context.MatchPhaseBridge.TryEndMatch();
            }
            // 경기가 끝나면 번호 보류를 닫는다 — 번호 없이 끝난 판에 늦게 온 번호를 붙이지 않는다.
            // 찍힌 판은 영향이 없다(보류가 이미 닫혀 있다).
            if (_context.Match.IsEnded)
            {
                _matchIdStamp.Cancel();
            }
        }

        private void SyncPerActorState()
        {
            IReadOnlyList<int> thieves = _context.Match.Thieves;
            RestraintStatistics stats = _context.Restraints.Statistics;
            int count = thieves.Count;
            if (count > MaxThieves)
            {
                Debug.LogWarning($"[NetworkMatchAuthority] 도둑 명부 {count}명 — 복제 용량 {MaxThieves}를 넘어 앞 {MaxThieves}명만 옮긴다");
                count = MaxThieves;
            }
            ThiefCountState = (byte)count;
            for (int i = 0; i < MaxThieves; i++)
            {
                if (i >= count)
                {
                    ThiefActorIds.Set(i, 0);
                    OutcomeStates.Set(i, 0);
                    RestrainedCounts.Set(i, 0);
                    RescueCounts.Set(i, 0);
                    RestrainedAtEnd.Set(i, false);
                    continue;
                }
                int actorId = thieves[i];
                ThiefActorIds.Set(i, actorId);
                OutcomeStates.Set(i, (byte)_context.Match.GetOutcome(actorId));
                RestrainedCounts.Set(i, ToByte(stats.GetRestrainedCount(actorId)));
                RescueCounts.Set(i, ToByte(stats.GetRescueCount(actorId)));
                RestrainedAtEnd.Set(i, stats.WasRestrainedAtEnd(actorId));
            }
            HomeownerRestrainCount = ToByte(stats.TotalRestrainCount);
        }

        // 횟수는 한 판에 255를 넘을 수 없지만(케이블타이 4개 중첩·구조 반복이라도), 넘치면 잘라
        // 되감기지 않게 한다.
        private static byte ToByte(int count) => (byte)Mathf.Clamp(count, 0, byte.MaxValue);
    }
}
