using System;
using Fusion;
using GetOut.Core;

namespace GetOut.Interaction.Network
{
    // 상태이상 조회 브리지 — Player 파트의 IIncapacitationQuery(아바타에 붙는 컴포넌트)를
    // 우리 배우 단위 계약 둘(IKnockoutSource·IIncapacitationSource)로 잇는다.
    // actorId → PlayerRef.FromRaw → Runner.TryGetPlayerObject → GetComponent<IIncapacitationQuery>.
    //
    // 러너를 조회 시점마다 함수로 받는 이유: 멀티피어 에디터 모드는 씬마다 러너가 따로라
    // 설치 시점에 하나를 붙잡아 두면 다른 피어 씬의 것을 잡을 수 있고, 세션 없는 단독
    // 검증 씬에는 러너가 아예 없다. 러너·아바타·컴포넌트 중 하나라도 없으면 "상태 없음"
    // 으로 답한다 — 기절 거짓 = 케이블타이 시작 거부, 상태이상 거짓 = 취소 사유 없음.
    // 둘 다 컨텍스트의 [테스트전용] 스텁과 같은 값이라 미배선과 배선 실패가 같은 길로 간다.
    //
    // 값은 [Networked] 복제 상태에서 읽으므로 모든 피어에서 조회할 수 있지만, 어댑터의
    // 판정 지점은 전부 StateAuthority 게이트 뒤라 실제로 쓰이는 값은 Host의 것이다.
    public sealed class IncapacitationQuerySource : IKnockoutSource, IIncapacitationSource
    {
        private readonly Func<NetworkRunner> _runner;

        public IncapacitationQuerySource(Func<NetworkRunner> runner)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        public bool TryGetKnockoutRemaining(int actorId, out float remainingSeconds)
        {
            if (!TryGetQuery(actorId, out IIncapacitationQuery query))
            {
                remainingSeconds = 0f;
                return false;
            }
            // 체력 소진 기절일 때만 참 — 수면·행동 불가는 Player 계약이 거짓으로 거른다.
            return query.TryGetKnockoutRemaining(out remainingSeconds);
        }

        public bool TryGetIncapacitation(int actorId, out IncapacitationKind kind)
        {
            if (!TryGetQuery(actorId, out IIncapacitationQuery query))
            {
                kind = IncapacitationKind.None;
                return false;
            }
            return query.TryGetIncapacitation(out kind);
        }

        private bool TryGetQuery(int actorId, out IIncapacitationQuery query)
        {
            query = null;
            NetworkRunner runner = _runner();
            if (runner == null)
            {
                return false;
            }
            if (!runner.TryGetPlayerObject(PlayerRef.FromRaw(actorId), out NetworkObject avatar) || avatar == null)
            {
                return false;
            }
            query = avatar.GetComponent<IIncapacitationQuery>();
            return query != null;
        }
    }
}
