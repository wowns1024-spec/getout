using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 자동차 어댑터 — 홀드형 횡전개 1호. 자동차 오브젝트에 붙는다.
    //
    // 같은 E가 상황에 따라 두 가지다: 밖에 있으면 탑승(즉시형), 타고 있으면 출발(2초 홀드).
    // 그래서 공통 창구를 재정의해 분기한다 — 릴레이는 여전히 종류를 모른다.
    // 판정은 전부 코어(CarSeats·CarDepartureRule)가 한다: 좌석 유무·역할·거리·시야·
    // 운전석 자격·시간 창 전부.
    public sealed class NetworkCarAuthority : NetworkHoldAuthorityBase
    {
        // GAME_RULES: 본게임 5분(300초) 개방 · 6분(360초) 경찰 도착.
        [SerializeField] private float _escapeOpensAtSeconds = 300f;
        [SerializeField] private float _escapeClosesAtSeconds = 360f;

        // 복제 상태 — 클라이언트 표시용. 좌석 상세(누가 어느 좌석인가)의 복제 형태는
        // Player 파트와 구독 방식 합의(08-26)의 실물을 맞출 때 확장한다.
        [Networked] public NetworkBool HasDeparted { get; private set; }
        [Networked] public byte OccupantCount { get; private set; }

        private CarDepartureRule _departureRule;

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
                SyncSeatState();
            }
            // 거부는 무응답 — 사유 통지(UI 문구)는 RPC 수신 가능해진 뒤 후속.
        }

        // 뗌은 홀드 취소만 의미 있다 — 탑승(즉시형)에는 사건이 아니고, 예약자 아니면 멱등 무시.
        public override void HostInteractReleased(PlayerRef requester)
        {
            base.HostInteractReleased(requester);
        }

        // 하차 — 입력 키 미배정이라 입구만 선개방(버튼 착륙 시 릴레이/입력 해석이 연결).
        public bool HostRequestDisembark(PlayerRef requester)
        {
            if (!HasStateAuthority || Context == null)
            {
                return false;
            }
            bool left = Context.CarSeats.Disembark(ActorIds.From(requester));
            if (left)
            {
                SyncSeatState();
            }
            return left;
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // 완료 커밋 — "출발은 되돌릴 수 없다". 유령 방지의 핵심 호출이라 빼먹을 수 없는
            // 자리(추상 훅)에 둔다.
            if (_departureRule.TryMarkDeparted(in snapshot, out IReadOnlyList<int> departedOccupants))
            {
                HasDeparted = true;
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
            OccupantCount = (byte)Context.CarSeats.OccupantCount;
        }
    }
}
