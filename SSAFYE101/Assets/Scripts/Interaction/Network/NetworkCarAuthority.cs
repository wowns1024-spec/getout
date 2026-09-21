using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 자동차 어댑터 — 홀드형 횡전개 1호. 자동차 오브젝트에 붙는다.
    //
    // 같은 E가 상황에 따라 두 가지다: 밖에 있으면 탑승(즉시형), 타고 있으면 출발(2초 홀드).
    // 그래서 공통 창구를 재정의해 분기한다 — 릴레이는 여전히 종류를 모른다.
    // 판정은 전부 코어(CarSeats·CarDepartureRule)가 한다: 좌석 유무·역할·거리·시야·
    // 운전석 자격·시간 창 전부.
    public sealed class NetworkCarAuthority : NetworkHoldAuthorityBase, ITrapExclusionZone
    {
        // 설치 금지 영역 — 차체 콜라이더 표면에서 이 여유 안쪽에는 함정을 놓을 수 없다(사용자 확정 2026-09-06 밤).
        [SerializeField] private float _trapExclusionMargin = 0.5f;

        public float TrapExclusionMargin => _trapExclusionMargin;

        // GAME_RULES: 본게임 5분(300초) 개방 · 6분(360초) 경찰 도착.
        [SerializeField] private float _escapeOpensAtSeconds = 300f;
        [SerializeField] private float _escapeClosesAtSeconds = 360f;

        // 좌석 앵커 — 프리팹의 좌석 자리. 색인 = 좌석 번호(0 = 조수석, 1~ = 짐칸).
        // Player 파트가 아바타 부착·카메라 기준으로 읽는다. 자세는 앵커의 Transform 그대로.
        [SerializeField] private Transform[] _seatAnchors;

        // 좌석 끈(m) — 탑승 중인 아바타가 차에서 이보다 멀어지면 강제 하차. Player의 좌석 부착이 없어도
        // "타고 나서 집으로 걸어가 싸우다 조수석이 출발하면 탈출"이 성립하지 않게 한다. 유효 거리(3)보다
        // 넉넉히 잡는다 — 아바타 원점이 캡슐 중심이라 차 옆에 서도 1m 남짓 차이가 난다.
        [SerializeField] private float _seatLeashMeters = 4f;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host의 좌석 장부(CarSeats)가 한다.
        [Networked] public NetworkBool HasDeparted { get; private set; }
        // 출발 확정 틱 — 출발 연출이 전 피어에서 같은 시점을 계산하는 기준.
        [Networked] public int DepartedTick { get; private set; }
        [Networked] public byte OccupantCount { get; private set; }

        // 좌석별 탑승자 — 색인 = 좌석 번호 = 탑승 순서("첫 번째 탑승 도둑은 조수석에
        // 배치하고 이후 탑승자는 뒷좌석에 순서대로 배치"). 값 = ActorId, 0 = 빈 좌석.
        // 이걸 복제해야 클라이언트가 "누가 어느 좌석인가"를 알아 몸을 붙이고 이동을 막고
        // 카메라를 바꾼다(Player 파트와 08-26 합의: 우리가 복제하고 Player가 구독).
        //
        // 출발 뒤에는 출발 순간 확정된 탑승자를 그대로 둔다 — 장부는 "빈 차"로 답하지만
        // 연출은 떠난 사람이 누구인지 알아야 한다.
        public const int MaxSeats = 4;
        [Networked, Capacity(MaxSeats)]
        private NetworkArray<int> SeatOccupants { get; }

        private CarDepartureRule _departureRule;
        private bool _seatCountWarned;

        public override InteractableKind Interactable => InteractableKind.EscapeCar;
        // "정원은 도둑 전원인 최대 4명" — 집주인에게는 후보가 아니다(역할 분리 2026-09-06).
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole) => requesterRole == PlayerRole.Thief;

        // 러너별 등록부(전 피어) — 좌석 앵커를 찾는 쪽이 클라이언트라 Host 전용으로 두면 못 찾는다.
        // 자동차는 한 경기에 하나지만 하네스가 한 프로세스에 러너를 여럿 띄우므로 러너로 가른다(419 와 같은 문법).
        // Context.CarAuthority 는 Host 전용으로 남긴다 — 그쪽은 장부를 직접 비우는 어댑터가 쓰는 자리다.
        private static readonly Dictionary<NetworkRunner, NetworkCarAuthority> ByRunner =
            new Dictionary<NetworkRunner, NetworkCarAuthority>();

        public static NetworkCarAuthority FindInRunner(NetworkRunner runner) =>
            runner != null && ByRunner.TryGetValue(runner, out NetworkCarAuthority car) && car != null ? car : null;

        public override void Spawned()
        {
            base.Spawned();
            if (Runner != null)
            {
                ByRunner[Runner] = this;
            }
            if (!HasStateAuthority || Context == null)
            {
                return;
            }
            // 이탈 정리처럼 좌석 장부를 직접 비우는 다른 어댑터가 복제 동기화를 부를 수 있게 자기 등록.
            Context.CarAuthority = this;
            SyncSeatState();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (runner != null && ByRunner.TryGetValue(runner, out NetworkCarAuthority mine) && mine == this)
            {
                ByRunner.Remove(runner);
            }
            base.Despawned(runner, hasState);
        }

        // --- 좌석 읽기(전 피어) — Player 파트의 구독 지점 ---

        public int SeatCount => _seatAnchors != null ? Mathf.Min(_seatAnchors.Length, MaxSeats) : MaxSeats;

        // 좌석 번호의 탑승자. 빈 좌석·범위 밖이면 거짓.
        public bool TryGetSeatOccupant(int seatIndex, out int actorId)
        {
            actorId = 0;
            if (seatIndex < 0 || seatIndex >= MaxSeats)
            {
                return false;
            }
            actorId = SeatOccupants[seatIndex];
            return actorId != 0;
        }

        // 배우의 좌석 번호. 타고 있지 않으면 거짓. 0이면 조수석 = 출발 권한자.
        public bool TryGetSeatIndex(int actorId, out int seatIndex)
        {
            seatIndex = -1;
            if (actorId == 0)
            {
                return false;
            }
            for (int i = 0; i < MaxSeats; i++)
            {
                if (SeatOccupants[i] == actorId)
                {
                    seatIndex = i;
                    return true;
                }
            }
            return false;
        }

        // 복제값 기준 탑승 여부 — 클라이언트의 이동 차단 판단용. Host 판정은 장부가 한다.
        public bool IsSeated(int actorId) => TryGetSeatIndex(actorId, out _);

        // 좌석 자리. 앵커가 안 붙었거나 범위 밖이면 거짓 — 호출자는 자동차 원점으로 폴백.
        public bool TryGetSeatAnchor(int seatIndex, out Transform anchor)
        {
            anchor = null;
            if (_seatAnchors == null || seatIndex < 0 || seatIndex >= _seatAnchors.Length)
            {
                return false;
            }
            anchor = _seatAnchors[seatIndex];
            return anchor != null;
        }

        // 좌석 장부를 어댑터 밖에서 바꾼 쪽(이탈 정리)이 부른다 — 복제값을 장부에 다시 맞춘다.
        public void HostSyncSeatState()
        {
            if (!HasStateAuthority || Context == null)
            {
                return;
            }
            SyncSeatState();
        }

        protected override IHoldInteractionRule CreateRule()
        {
            if (Context == null)
            {
                // 좌석 장부는 컨텍스트 공유 실물이다 — 없으면 배선 오류라 어댑터가 침묵한다.
                Debug.LogWarning("[NetworkCarAuthority] 장부 컨텍스트가 씬에 없다 — 자동차가 배선되지 않는다");
                return null;
            }
            _departureRule = new CarDepartureRule(
                Context.CarSeats,
                new EscapeTimeWindow(_escapeOpensAtSeconds, _escapeClosesAtSeconds));
            return _departureRule;
        }

        // 밖에 있으면 탑승(즉시형), 타고 있으면 출발 홀드 시작.
        public override void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || Context == null)
            {
                return;
            }
            if (Context.CarSeats.IsAboard(ActorIds.From(requester)))
            {
                base.HostInteractPressed(requester);
                return;
            }

            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return;
            }
            CarBoardingResult result = Context.CarSeats.TryBoard(in snapshot);
            if (result.Allowed)
            {
                HostRememberBoardPosition(requester);
                SyncSeatState();
                return;
            }
            Context.NotifyDenied(requester, InteractionDenial.CarBoarding(result.Reason));
        }

        // <b>탄 자리를 적어 둔다 — 내릴 때 그 자리로 돌려보내려고</b>(사용자 요청 2026-09-19:
        // "하차할 땐 E 눌렀던 위치에서 다시 내리게끔").
        //
        // 적는 곳은 좌석 장부가 아니라 <b>배우의 릴레이</b>다. 좌석은 내리면 비는데 아바타를 옮기는
        // Player 는 하차한 그 틱에 값을 읽는다(IInteractionStateQuery.SeatExitPosition 주석).
        //
        // 시점이 여기인 이유: 탑승을 허가한 <b>바로 그 순간</b>이 아바타가 아직 차 밖에 서 있는
        // 마지막 순간이다. 한 틱만 늦어도 Player 가 아바타를 좌석으로 옮겨 자리를 잃는다.
        private void HostRememberBoardPosition(PlayerRef requester)
        {
            if (!Runner.TryGetPlayerObject(requester, out NetworkObject avatar) || avatar == null)
            {
                return;
            }
            InteractionInputRelay relay = avatar.GetComponent<InteractionInputRelay>();
            if (relay != null)
            {
                relay.HostRememberSeatExit(avatar.transform.position);
            }
        }

        // 뗌은 홀드 취소만 의미 있다 — 탑승(즉시형)에는 사건이 아니고, 예약자 아니면 멱등 무시.
        public override void HostInteractReleased(PlayerRef requester)
        {
            base.HostInteractReleased(requester);
        }

        // 자발 하차(Q, 릴레이가 부른다). 수면·행동 불가 중엔 막힌다 — 상호작용 차단이고, 좌석을 유지한 채 회복을
        // 기다리는 것이 원문(승계 없음)이다. 강제 하차(기절·끈 밖·이탈)는 좌석 장부의 Disembark를 직접 쓴다.
        public bool HostRequestDisembark(PlayerRef requester)
        {
            if (!HasStateAuthority || Context == null)
            {
                return false;
            }
            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return false;
            }
            if (!Context.CarSeats.TryDisembark(in snapshot, out CarBoardingDenyReason reason))
            {
                Context.NotifyDenied(requester, InteractionDenial.CarDisembark(reason));
                return false;
            }
            SyncSeatState();
            return true;
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork(); // 출발 홀드 생명주기
            HostTickOccupants();
        }

        // 탑승자 매 틱 검사 — 기절은 강제 하차(코어 ApplyIncapacitation: 기절만 하차, 수면·행동 불가는
        // 좌석 유지·승계 없음), 끈 밖은 하차. 둘 다 좌석 장부를 직접 바꾸므로 복제를 다시 맞춘다.
        // 기절 하차는 원문("체력 소진 기절로 강제 하차하면" 승계)인데 부르는 곳이 없었다.
        private void HostTickOccupants()
        {
            if (!HasStateAuthority || Context == null)
            {
                return;
            }
            CarSeats seats = Context.CarSeats;
            if (seats.HasDeparted || seats.OccupantCount == 0)
            {
                return;
            }
            bool changed = false;
            IReadOnlyList<int> occupants = seats.Occupants;
            // 하차가 목록을 줄이므로 뒤에서 앞으로 돈다.
            for (int i = occupants.Count - 1; i >= 0; i--)
            {
                int actorId = occupants[i];
                if (Context.IncapacitationSource.TryGetIncapacitation(actorId, out IncapacitationKind kind)
                    && seats.ApplyIncapacitation(actorId, kind))
                {
                    changed = true;
                    continue;
                }
                if (Runner.TryGetPlayerObject(PlayerRef.FromRaw(actorId), out NetworkObject avatar) && avatar != null
                    && Vector3.Distance(avatar.transform.position, transform.position) > _seatLeashMeters
                    && seats.Disembark(actorId))
                {
                    changed = true;
                }
            }
            if (changed)
            {
                SyncSeatState();
            }
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // 완료 커밋 — "출발은 되돌릴 수 없다". 유령 방지의 핵심 호출이라 빼먹을 수 없는
            // 자리(추상 훅)에 둔다.
            if (_departureRule.TryMarkDeparted(in snapshot, out IReadOnlyList<int> departedOccupants))
            {
                HasDeparted = true;
                DepartedTick = Runner.Tick;
                SyncSeatState();
                // 탑승자 반출·개인 결과 확정·종료 판정 — 원자 순서는 코어(ResolveCarDeparture)
                // 한 호출 안에 있다. 미배선(단독 검증 씬)이면 출발 사실까지만.
                NetworkMatchAuthority match = Context.MatchAuthority;
                if (match != null && match.IsMatchReady)
                {
                    match.HostResolveCarDeparture(departedOccupants);
                }
            }
        }

        private void SyncSeatState()
        {
            CarSeats seats = Context.CarSeats;
            OccupantCount = (byte)seats.OccupantCount;
            // 출발 전 = 현재 탑승자, 출발 후 = 출발 순간 확정된 탑승자(떠난 사람).
            IReadOnlyList<int> occupants = seats.HasDeparted ? seats.DepartedOccupants : seats.Occupants;
            if (occupants.Count > MaxSeats && !_seatCountWarned)
            {
                _seatCountWarned = true;
                Debug.LogWarning($"[NetworkCarAuthority] 탑승자 {occupants.Count}명이 복제 좌석 {MaxSeats}칸을 넘는다 — 정원 설정과 MaxSeats를 맞춰야 한다", this);
            }
            for (int i = 0; i < MaxSeats; i++)
            {
                SeatOccupants.Set(i, i < occupants.Count ? occupants[i] : 0);
            }
        }
    }
}
