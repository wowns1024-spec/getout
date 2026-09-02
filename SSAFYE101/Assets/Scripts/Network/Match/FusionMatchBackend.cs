using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 경기 국면을 실어 나르는 복제 오브젝트. <see cref="FusionLobbyBackend"/> 와 같은 모양이다.
    ///
    /// <para>
    /// <b>판정은 여기 없다.</b> 전이 규칙은 <see cref="MatchPhaseRules"/> 가 전부 갖고 있고
    /// 이 클래스는 규칙을 부르고 결과를 복제하는 껍데기다. 씬 없이 검증하기 위해 그렇게 나눴다.
    /// </para>
    ///
    /// <para>
    /// <b>왜 로비 백엔드에 얹지 않았나.</b> 로비 백엔드가 <c>Runner.LoadScene</c> 을 넘어
    /// 사는지 확인하지 못했다 (2026-09-02). 안 살면 국면이 씬 전환에서 통째로 사라진다.
    /// 경기용으로 따로 스폰하면 그 전제가 필요 없다.
    /// </para>
    ///
    /// <para>
    /// <b>경과 시간은 여기서 재지 않는다.</b> 시계의 주인은 별도 Task 다. 이 클래스는
    /// 세션 경과 초를 받아 규칙에 넘길 뿐이다 — <c>EscapeTimeWindow</c> 가 값을 받아
    /// 판정만 하는 것과 같은 이유다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FusionMatchBackend : NetworkBehaviour
    {
        /// <summary>
        /// Host 가 확정한 현재 국면. 클라이언트는 복제로 받기만 한다.
        ///
        /// <para>
        /// <b>국면 값 자체를 복제한다.</b> 경과 초만 복제하고 판정을 각자 하면
        /// 경계에서 피어마다 다른 국면을 본다.
        /// </para>
        /// </summary>
        [Networked]
        private MatchPhase ReplicatedPhase { get; set; }

        /// <summary>
        /// 세션이 시작된 Tick + 1. <b>이 값 하나만 복제한다.</b>
        ///
        /// <para>
        /// 초를 매 프레임 실어 보내지 않는다. 전 피어가 같은 <c>Tick</c> 과 같은
        /// <c>DeltaTime</c> 을 보므로 각자 계산해도 같은 값이 나온다
        /// (<see cref="MatchClock"/>).
        /// </para>
        ///
        /// <para>
        /// <b>1 을 더해 담는 이유</b>는 <c>[Networked]</c> 기본값 0 을 「아직 안 찍힘」으로
        /// 쓰기 위해서다. Tick 0 도 유효한 시작점이라 0 을 그냥 「없음」으로 쓸 수 없고,
        /// -1 을 「없음」으로 두면 복제 기본값이 0 이라 아무도 -1 을 넣지 않는다.
        /// </para>
        ///
        /// <para>준비 시작이 0 초다. 본게임 경과는 여기서 60초를 뺀 값이다.</para>
        /// </summary>
        [Networked]
        private int StoredSessionStartTick { get; set; }

        /// <summary>세션 시작 Tick. 아직 안 찍혔으면 <see cref="MatchClock.NoTick"/> 이다.</summary>
        private int SessionStartTick => MatchClock.FromStored(StoredSessionStartTick);

        /// <summary>
        /// <c>Spawned()</c> 가 끝났는가.
        ///
        /// <b>false 인 동안에는 이 객체의 어떤 멤버도 건드리면 안 된다.</b>
        /// 러너는 <c>Spawned()</c> 전에도 이 컴포넌트를 목록에 넣어주는데, 그때
        /// <c>[Networked]</c> 속성이나 <c>HasStateAuthority</c> 를 읽으면 예외가 난다
        /// (<see cref="FusionLobbyBackend"/> 에서 2026-08-27 에 실제로 걸렸다).
        /// </summary>
        public bool IsReady { get; private set; }

        /// <summary>
        /// 이 피어가 Host 인가. 이 오브젝트는 Host 가 스폰하므로 State Authority 와 같다.
        /// <see cref="IsReady"/> 를 먼저 보는 이유는 디스폰된 뒤 접근 자체가 터지기 때문이다.
        /// </summary>
        public bool IsHost => IsReady && HasStateAuthority;

        /// <summary>
        /// 지금 국면. 복제가 도착하기 전에는 <see cref="MatchPhase.Preparation"/> 이다.
        ///
        /// <para>
        /// 준비를 기본값으로 두는 이유는 그것이 유일하게 안전한 오답이기 때문이다 —
        /// 늦게 받은 피어가 잠깐 준비로 보이면 다음 복제에 따라잡지만, 종료로 보이면
        /// 그 사이에 종료 연출이 뜬다.
        /// </para>
        /// </summary>
        public MatchPhase Phase => IsReady ? ReplicatedPhase : MatchPhase.Preparation;

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                ReplicatedPhase = MatchPhase.Preparation;

                // 준비 시작이 여기다. 이 백엔드는 본게임 씬을 다 읽은 뒤에 뜨므로
                // 스폰 시점이 곧 경기 세션의 0초다.
                StoredSessionStartTick = MatchClock.ToStored(Runner.Tick);
            }

            IsReady = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsReady = false;
        }

        /// <summary>
        /// 준비 시작부터 흐른 초. 백엔드가 아직 안 섰으면 0 이다.
        ///
        /// <para>
        /// 전 피어가 같은 값을 본다 — 시작 Tick 하나만 복제하고 각자 계산하기 때문이다.
        /// </para>
        ///
        /// <para>
        /// <b>바깥에 열지 않는다.</b> 이 값만 보면 「시계 없음」과 「준비 시작 순간」이
        /// 구분되지 않는다. 그 구분이 필요해서 <c>NetworkServices.TryGetMatchElapsedSeconds</c>
        /// 를 계약 입구로 뒀는데, 가드 없는 문을 같이 열어두면 쓰는 쪽이 아무거나 고른다.
        /// </para>
        /// </summary>
        internal float SessionElapsedSeconds
            => IsReady == false || Runner == null
                ? 0f
                : MatchClock.ElapsedSeconds(Runner.Tick, SessionStartTick, Runner.DeltaTime);

        /// <summary>
        /// 본게임 경과 초. 준비 60초를 뺀 값이라 <b>준비 중에는 음수다.</b>
        ///
        /// <para>
        /// <c>EscapeTimeWindow.JudgeAt</c> 이 받을 값이 이것이다. 국면 전이도 같은
        /// 원본에서 나오므로 둘이 갈릴 수 없다.
        /// </para>
        ///
        /// <para>
        /// <b>바깥에 열지 않는다.</b> 시계가 안 찍힌 동안 -60 을 돌려주는데, 그 값은
        /// 「준비 시작 순간」이라는 유효한 값처럼 보여 「시계 없음」과 구분되지 않는다.
        /// 밖에서는 <c>NetworkServices.TryGetMatchElapsedSeconds</c> 만 쓴다.
        /// </para>
        /// </summary>
        internal float MatchElapsedSeconds
            => MatchPhaseRules.ToMatchElapsedSeconds(SessionElapsedSeconds);

        /// <summary>
        /// 시계가 돌기 시작했는가. 스폰 전이거나 시작 Tick 이 안 찍혔으면 false 다.
        ///
        /// <para>
        /// <b>값을 내는 쪽과 같은 조건을 봐야 한다.</b> <see cref="SessionElapsedSeconds"/> 는
        /// 러너가 없으면 0 을 돌려주는데, 여기서 러너를 안 보면 「시계가 돈다」고 답하면서
        /// 준비 시작값(-60)을 같이 내보내게 된다. 두 가드의 조건이 어긋나면 그 자리가 생긴다.
        /// </para>
        ///
        /// <para>
        /// <c>FusionLobbyBackend.IsHost</c> 도 같은 이유로 <c>IsReady</c> 를 먼저 본다 —
        /// 디스폰된 뒤에는 접근 자체가 터진다.
        /// </para>
        /// </summary>
        public bool HasClock
            => IsReady && Runner != null && MatchClock.HasStarted(SessionStartTick);

        /// <summary>
        /// <b>Host 만</b> 매 틱 국면을 밀어 올린다.
        ///
        /// <para>
        /// 클라이언트는 아무것도 하지 않는다 — 국면 값 자체를 복제로 받기 때문이다.
        /// 각 피어가 자기 계산으로 국면을 올리면 경계에서 서로 다른 값을 본다.
        /// </para>
        ///
        /// <para>
        /// <c>Update</c> 가 아니라 <c>FixedUpdateNetwork</c> 인 이유는 <c>Runner.Tick</c> 이
        /// 여기서만 시뮬레이션 틱과 맞기 때문이다.
        /// </para>
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority == false) { return; }

            HostAdvanceByTime(SessionElapsedSeconds);
        }

        /// <summary>
        /// 시간으로 갈 수 있는 데까지 국면을 올린다. <b>Host 만 실제로 바꾼다.</b>
        ///
        /// <para>
        /// 클라이언트가 불러도 아무 일도 일어나지 않고 false 가 돌아온다. 막지 않으면
        /// 각 피어가 자기 시계로 국면을 올려 경계에서 서로 다른 값을 보게 된다.
        /// </para>
        /// </summary>
        /// <param name="sessionElapsedSeconds">준비 시작부터의 초. 준비 60초를 포함한다.</param>
        /// <returns>국면이 바뀌었으면 true.</returns>
        public bool HostAdvanceByTime(float sessionElapsedSeconds)
        {
            if (IsHost == false) { return false; }

            var next = MatchPhaseRules.ResolveByTime(ReplicatedPhase, sessionElapsedSeconds);

            return HostSetPhase(next);
        }

        /// <summary>
        /// 조기 종료를 반영한다. <b>Host 만 실제로 바꾼다.</b>
        ///
        /// <para>
        /// 탈출로 소진·전원 속박·전원 결과 확정은 Interaction 안에서 나므로 시간으로는
        /// 알 수 없다. 그 통보를 받은 쪽이 이 함수를 부른다.
        /// </para>
        /// </summary>
        /// <returns>국면이 바뀌었으면 true. 이미 종료였으면 false 다.</returns>
        public bool HostEndMatch()
        {
            if (IsHost == false) { return false; }

            return HostSetPhase(MatchPhase.Ended);
        }

        /// <summary>
        /// 국면을 옮긴다. 허용되지 않는 전이는 조용히 무시한다.
        ///
        /// <para>
        /// <b>여기가 복제 값을 쓰는 유일한 자리다.</b> 여러 곳에서 쓰면 전이 검사를
        /// 지나치는 경로가 생긴다.
        /// </para>
        /// </summary>
        private bool HostSetPhase(MatchPhase next)
        {
            if (MatchPhaseRules.CanTransition(ReplicatedPhase, next) == false) { return false; }

            ReplicatedPhase = next;

            return true;
        }
    }
}
