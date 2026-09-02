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
            }

            IsReady = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsReady = false;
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
