using System;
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
        /// 이 경기의 식별 번호. <b>0 은 「아직 안 찍힘」이다</b> —
        /// <see cref="StoredSessionStartTick"/> 과 같은 규약이고,
        /// <c>MatchId</c> 의 미설정과도 같은 값이다.
        ///
        /// <para>
        /// <b>왜 결과에 번호가 필요한가.</b> 결과 조립은 명부·개인 결과·종료 사유를
        /// 각각 다른 곳에서 읽어 모은다. 그 사이에 경기가 바뀌면 <b>서로 다른 경기의
        /// 조각이 한 결과로 묶인다</b> — 예외도 로그도 없이 남의 경기 결과가 화면에 뜬다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ <see cref="StoredSessionStartTick"/> 과 합치지 않는다.</b>
        /// 둘 다 <c>Spawned</c> 에서 찍히지만 <b>뜻이 다르다</b> —
        /// 하나는 시계의 기준점이고 하나는 「이 데이터가 이 경기 것인가」의 답이다.
        /// 합쳐 두면 <b>시계만 다시 맞춰야 하는 날(준비 시간 재시작 같은) 경기 번호가
        /// 같이 바뀌어</b>, 이미 나간 결과가 지난 경기 것으로 판정된다.
        /// </para>
        ///
        /// <para>
        /// 전에는 둘 다 <c>Tick</c> 에서 뽑아 값까지 같아졌는데, 지금은 번호를 UTC
        /// 시계에서 뽑아 겹치지 않는다. <b>그래도 나눠 두는 이유는 위와 같다</b> —
        /// 값이 다른 것과 뜻이 다른 것은 별개다.
        /// </para>
        /// </summary>
        [Networked]
        private int StoredMatchNumber { get; set; }

        /// <summary>
        /// 이 경기의 번호. <b>스폰 전에는 <see cref="GetOut.Network.MatchId.None"/> 이다.</b>
        ///
        /// <para>
        /// <see cref="IsReady"/> 를 먼저 보는 이유는 디스폰된 뒤 <c>[Networked]</c>
        /// 접근 자체가 터지기 때문이다 — <see cref="IsHost"/> 와 같은 방어다.
        /// </para>
        /// </summary>
        public MatchId MatchId
            => IsReady ? MatchId.FromNetworkValue(StoredMatchNumber) : MatchId.None;

        /// <summary>
        /// 새 경기 번호를 만든다. <b>Host 에서 한 번만 읽고 복제된다.</b>
        ///
        /// <para>
        /// <b>왜 시계에서 뽑나.</b> 세션 안에서 다시 쓰이지 않을 값이 필요한데,
        /// 백엔드는 경기가 끝나면 디스폰돼서 <b>「지난 번호가 무엇이었나」를 들고 있을
        /// 자리가 없다.</b> 밖에 카운터를 두면 그 카운터의 수명을 또 관리해야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>100ns 틱을 약 0.1초 단위로 줄여 담는다.</b> <c>int</c> 로 복제해야 해서
        /// 폭을 줄이는데, 이 해상도면 한 바퀴가 7년이라 한 세션에서 재사용될 일이 없다.
        /// 같은 값이 두 번 나오려면 <b>두 경기가 같은 0.1초에 서야</b> 하는데,
        /// 씬 전환만으로도 그보다 오래 걸린다.
        /// </para>
        /// </summary>
        private static int NextMatchNumber()
        {
            var value = (int)((System.DateTime.UtcNow.Ticks >> 20) & 0x7FFFFFFF);

            // 0 은 「아직 안 찍힘」이라 쓸 수 없다. 7년에 한 번 오는 값이지만 막아 둔다.
            return value == 0 ? 1 : value;
        }

        /// <summary>
        /// 경기 시작이 막힌 사유. 비어 있으면 막히지 않았다.
        ///
        /// <para>
        /// <b>복제한다.</b> 검사는 Host 만 도니 로컬 문자열로 두면 클라이언트 UI 가 못 본다.
        /// 평문 <c>string</c> 은 <c>[Networked]</c> 로 쓸 수 없어 고정 길이를 쓴다.
        /// </para>
        ///
        /// <para>
        /// <b>문구는 Network 가 만들지 않는다.</b> 등록된 검사가 돌려준 문자열을 그대로 담는다 —
        /// 무엇이 없어서 못 시작하는지는 Interaction 만 안다.
        /// </para>
        /// </summary>
        [Networked]
        public NetworkString<_128> MatchStartBlockReason { get; private set; }

        /// <summary>
        /// 경기 시작이 막혔는가.
        ///
        /// <para>
        /// <b>사유 문자열에서 파생하지 않고 따로 복제한다.</b> 이유가 둘이다 —
        /// <c>NetworkString&lt;_N&gt;.Length</c> 가 「담긴 글자 수」인지 「용량」인지
        /// 확인할 수 없고(Fusion 이 DLL 이다), 용량이면 이 값이 언제나 true 가 되어
        /// <b>경기가 아무데서도 시작되지 않는다.</b> `ToString()` 비교는 매 틱
        /// 문자열을 만들어 GC 를 쓴다.
        /// </para>
        ///
        /// <para>
        /// <b>두 값은 같은 자리에서 함께 쓴다</b>(<see cref="HostRunStartCheckIfDue"/>).
        /// 쓰는 곳이 하나면 어긋날 수 없다.
        /// </para>
        /// </summary>
        public bool IsMatchStartBlocked => IsReady && StartBlocked;

        /// <summary>시작이 막혔음을 나타내는 복제 플래그. 사유와 같은 자리에서 쓴다.</summary>
        [Networked]
        private NetworkBool StartBlocked { get; set; }

        /// <summary>
        /// 시작 조건 검사. Host 가 준비 → 침입 전이 직전에 한 번 부른다.
        /// 등록은 <c>NetworkServices.RegisterMatchStartCheck</c> 가 받는다.
        /// </summary>
        private Func<string> _startCheck;

        /// <summary>검사를 이미 돌렸는가. 결과가 안 바뀌므로 한 번만 본다.</summary>
        private bool _startCheckDone;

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

        /// <summary>
        /// 국면이 바뀐 순간. <b>새 국면</b>을 넘긴다.
        ///
        /// <para>
        /// <c>UI_UX</c> 8.5 가 「단계 전환 시 짧은 공지」와 「본게임 5분에 자동차·하수구
        /// 활성화 자막」을 요구한다. <b>공지는 「바뀐 순간」이 있어야 띄운다.</b>
        /// 조회만 있으면 쓰는 쪽이 직전 값을 들고 매 프레임 비교해야 하는데,
        /// 그게 폴링이고 계약 v1 불변조건 6 이 금지한다.
        /// </para>
        ///
        /// <para>
        /// 밖으로는 <c>NetworkServices.MatchPhaseChanged</c> 가 이어 낸다.
        /// UI 는 백엔드를 직접 보지 않는다 — 백엔드는 경기마다 교체되는 오브젝트라
        /// 구독을 UI 가 관리하면 판마다 다시 붙어야 한다.
        /// </para>
        /// </summary>
        internal event Action<MatchPhase> PhaseChanged;

        /// <summary>
        /// 마지막으로 알린 국면. <see cref="Render"/> 의 기준선이다.
        ///
        /// <para>
        /// <b>스폰 시점 값으로 잡는다.</b> 그래야 이미 진행 중인 판에 늦게 들어온 피어가
        /// 「탈출로 전이」를 받지 않는다 — 그 피어에게 전이는 일어난 적이 없다.
        /// </para>
        /// </summary>
        private MatchPhase _lastNotifiedPhase;

        /// <summary>
        /// 국면·시계·남은 시간을 <b>한 번에</b> 낸 값.
        ///
        /// <para>
        /// 세 값을 따로 읽으면 그 사이에 값이 바뀌어 「국면은 침입인데 시계는 없음」 같은
        /// 찢어진 조합이 나온다. 여기서 <see cref="SessionElapsedSeconds"/> 를 한 번만
        /// 읽어 만들면 그 자리가 없다.
        /// </para>
        ///
        /// <para>
        /// 남은 시간 계산은 <see cref="MatchPhaseRules.RemainingSecondsIn"/> 이 한다 —
        /// GAME_RULES 지식은 이 클래스가 아니라 규칙 쪽에 둔다.
        /// </para>
        ///
        /// <para>
        /// <b>모르는 국면이 오면 여기서 예외가 난다.</b> 규칙 쪽이 그렇게 만들어져 있고,
        /// 이 자리는 UI 가 타이머를 그리려고 매 프레임 읽는 곳이라 <b>프레임마다 던진다.</b>
        /// 그걸 삼키지 않는 이유는, 그 상황이 오는 경로가 실질적으로 하나이기 때문이다 —
        /// <b>누군가 <c>MatchPhase</c> 에 국면을 더하고 규칙 표를 안 고친 것.</b>
        /// 조용히 기본값을 내면 그 실수가 「타이머가 0 에서 안 움직인다」로만 보이고
        /// 원인을 못 찾는다. 시끄럽게 죽는 편이 개발 중에 빨리 잡힌다.
        /// </para>
        ///
        /// <para>
        /// 버전이 다른 빌드끼리 붙어 범위 밖 값이 오는 경우는 Photon <c>AppVersion</c> 이
        /// 세션 단계에서 막는다. <c>FusionSessionBackend.BuildAppSettings</c> 가 그 값을
        /// 빌드 버전(<c>Application.version</c>)으로 채운다.
        ///
        /// <b>★ 다만 조건이 있다 — 릴리스마다 <c>bundleVersion</c> 을 올려야 성립한다.</b>
        /// 버전을 안 올리고 이 enum 만 늘리면 두 빌드가 같은 가상 AppId 에 남아 그대로 붙고,
        /// 여기서 던지는 것이 그때의 유일한 신호가 된다.
        /// </para>
        /// </summary>
        internal MatchPhaseSnapshot Snapshot
        {
            get
            {
                // 스폰 전에는 [Networked] 접근 자체가 터진다. Phase 는 그걸 가려주지만
                // SessionElapsedSeconds 를 같이 부르므로 여기서 한 번에 막는다.
                if (IsReady == false)
                {
                    return MatchPhaseSnapshot.NotReady;
                }

                // 한 번만 읽는다. 두 번 읽으면 그 사이에 틱이 넘어가 국면과 시간이 갈린다.
                var elapsed = SessionElapsedSeconds;
                var phase = ReplicatedPhase;

                return new MatchPhaseSnapshot(
                    phase,
                    hasClock: HasClock,
                    remainingSeconds: MatchPhaseRules.RemainingSecondsIn(phase, elapsed));
            }
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                ReplicatedPhase = MatchPhase.Preparation;

                // 준비 시작이 여기다. 이 백엔드는 본게임 씬을 다 읽은 뒤에 뜨므로
                // 스폰 시점이 곧 경기 세션의 0초다.
                StoredSessionStartTick = MatchClock.ToStored(Runner.Tick);

                // 경기 번호도 같은 자리에서 찍는다.
                //
                // Runner.Tick 을 쓰다가 UTC 시계로 바꿨다 (2026-09-14).
                // 결함을 봐서가 아니다 — 실측에서 Tick 은 한 세션 안에서 단조였다.
                //
                //   14157 → 34087 → 35614     씬 전환 둘을 건너 64.0 틱/초
                //
                // 바꾸는 이유는 전제 수다. Tick 이 서려면 둘이 필요하다.
                //
                //   ① 한 세션 안에서 단조일 것          실측으로 확인됐다
                //   ② 세션 경계에서 결과 캐시가 비워질 것  NetworkServices 의
                //      HandleLobbyExited 가 해 준다. 다만 이건 설계 근거로 삼은
                //      것이 아니라 나중에 코드를 읽다가 안 것이다
                //
                // Tick 은 러너 수명에 매인 값이라 러너가 새로 서면 0 부터 다시 센다.
                // 한 Play 안에서도 방을 나갔다 들어오면 새 러너라 작은 값이 다시
                // 나온다. 「이 데이터가 이 경기 것인가」를 답하는 값이 그 성질에
                // 기대지 않는 편이 낫다 — UTC 는 러너 수명과 무관하다.
                //
                // Host 에서 한 번 읽어 복제되므로 전 피어가 같다. 자릿수를 줄여
                // int 에 담는 방법은 NextMatchNumber 주석에 적었다.
                StoredMatchNumber = NextMatchNumber();

                // Fusion 은 네트워크 오브젝트를 재사용한다. 지난 경기의 차단 사유가
                // 남으면 새 판이 시작부터 막힌다 — 여기서 비우는 것이 유일한 자리다.
                StartBlocked = false;
                MatchStartBlockReason = string.Empty;
            }

            // 로컬 상태도 같이 되돌린다. 재사용된 인스턴스면 true 로 남아 검사를 건너뛴다.
            _startCheckDone = false;

            // 알림 기준선을 「지금 값」으로 잡는다. Host 는 방금 준비로 되돌렸고,
            // 클라이언트는 Fusion 이 스폰에 실어 준 현재 국면이 들어 있다.
            //
            // 진행 중인 판에 늦게 들어온 피어가 「탈출로 전이」를 받지 않게 하는 자리다.
            // 여기서 Preparation 으로 고정하면 그 피어에게 없던 전이가 두 번 발생한다.
            _lastNotifiedPhase = ReplicatedPhase;

            IsReady = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsReady = false;

            // 구독은 여기서 끊지 않는다.
            //
            // 처음엔 PhaseChanged = null 을 넣었다. 「재사용될 오브젝트에 지난 판의
            // 구독이 남는다」가 걱정이었는데, 그 걱정이 만드는 구멍이 더 컸다.
            //
            // ① 지우지 않아도 디스폰된 오브젝트는 알릴 수 없다 — Render 가 첫 줄에서
            //    IsReady == false 로 되돌아간다.
            // ② 지우면 구독의 주인이 둘이 된다. NetworkServices 는 자기가 아직 구독
            //    중이라고 알고 있는데(_matchBackend 가 그대로 이 객체를 가리킨다)
            //    실제로는 끊겨 있다. 그 상태에서 이 인스턴스가 다시 Spawned 되면
            //    BeginLookingForMatchBackend 가 「_matchBackend != null」로 되돌아가
            //    재구독이 영영 안 일어난다 — 그 판의 전이 공지가 조용히 사라진다.
            //
            // 끊는 곳은 NetworkServices.ReleaseMatchBackend 한 곳이다.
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

            var elapsed = SessionElapsedSeconds;

            HostRunStartCheckIfDue(elapsed);
            HostAdvanceByTime(elapsed);
        }

        /// <summary>
        /// 국면이 바뀌었으면 알린다. <b>Host·Client 양쪽에서 돈다.</b>
        ///
        /// <para>
        /// <b><c>Render</c> 인 이유</b>는 <see cref="FusionLobbyBackend.Render"/> 와 같다 —
        /// 이 값은 화면에 보이는 상태이고, 복제 스냅샷이 도착하는 시점이 시뮬레이션
        /// 틱과 맞지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>Host 를 빼지 않는다.</b> 로비 백엔드는 Host 를 일찍 되돌려보내는데,
        /// 거기서는 복제 배열이 코어 목록의 <b>사본</b>이라 되먹이면 원본이 낡은 값으로
        /// 덮이기 때문이다. 여기는 되먹일 원본이 없다 — 알림 하나를 낼 뿐이고,
        /// 「전이 공지」는 Host 화면에도 떠야 한다.
        /// </para>
        ///
        /// <para>
        /// <b><c>ChangeDetector</c> 를 쓰지 않는다.</b> 직전 값과 비교하는 것이 곧
        /// 감지라서 둘을 같이 쓰면 판정이 두 곳이 된다. 그리고 <c>copyInitial: false</c>
        /// 는 첫 검사에서 전 속성을 「바뀜」으로 잡으므로, 스폰 직후 <b>바뀌지도 않은
        /// 준비 전이</b>가 한 번 발생한다.
        /// </para>
        ///
        /// <para>
        /// <b>늦게 들어온 피어는 이 이벤트를 못 받는다.</b> 기준선을 스폰 시점의 값으로
        /// 잡기 때문이다 — 그 피어에게는 전이가 일어난 적이 없으므로 공지할 것도 없다.
        /// 현재 값은 <see cref="Snapshot"/> 으로 얻는다. 조회와 이벤트가 각각 있는
        /// 이유가 이것이다.
        /// </para>
        /// </summary>
        public override void Render()
        {
            if (IsReady == false) { return; }

            var phase = ReplicatedPhase;

            if (phase == _lastNotifiedPhase) { return; }

            // 먼저 옮긴다. 구독자가 던져도 같은 전이를 매 프레임 다시 알리지 않는다.
            _lastNotifiedPhase = phase;

            // 구독자는 씬 오브젝트라 구독을 안 풀고 사라질 수 있다. 그 예외가
            // Render 로 올라가면 이 프레임의 다른 렌더가 끊긴다 —
            // NetworkServices 가 자기 이벤트를 감싸는 것과 같은 이유다.
            try
            {
                PhaseChanged?.Invoke(phase);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"국면 변경 구독자가 던졌습니다. phase={phase} — 전환 공지가 안 떴을 수 있습니다.", this);
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 시작 조건을 <b>준비 → 침입 전이 직전에 한 번</b> 본다.
        ///
        /// <para>
        /// <b>준비 진입 순간에 보면 안 된다.</b> Interaction 설치 컴포넌트가 <c>Start()</c> 에서
        /// 훅을 등록하므로, 그때 검사하면 등록 전이라 「미등록 통과」로 끝난다 —
        /// 검증이 있는데 없는 것처럼 동작한다 (J3 지적, 2026-09-02).
        /// </para>
        ///
        /// <para>
        /// 준비 60초가 끝나는 시점에는 등록이 반드시 끝나 있다. 결과는 씬 구성을 보는 것이라
        /// 바뀌지 않으므로 한 번만 본다.
        /// </para>
        ///
        /// <para><b>미등록이면 통과다.</b> 어댑터가 아직 씬에 없어도 경기가 돌아야 한다.</para>
        /// </summary>
        private void HostRunStartCheckIfDue(float sessionElapsedSeconds)
        {
            if (_startCheckDone) { return; }
            if (ReplicatedPhase != MatchPhase.Preparation) { return; }

            // 전이가 성립하는 순간이 검사 시점이다. 규칙에 같은 질문을 던져 시점을 맞춘다 —
            // 60초를 여기서 다시 세면 규칙과 어긋날 자리가 생긴다.
            var wouldAdvance =
                MatchPhaseRules.ResolveByTime(MatchPhase.Preparation, sessionElapsedSeconds)
                != MatchPhase.Preparation;

            if (wouldAdvance == false) { return; }

            _startCheckDone = true;

            if (_startCheck == null) { return; }

            string reason;

            // 남의 델리게이트다. 던지면 「검사를 못 돌린 것」이지 「통과」가 아니다.
            //
            // 감싸지 않으면 예외가 FixedUpdateNetwork 로 전해져 그 틱의 국면 전이가
            // 사라지고, _startCheckDone 이 이미 true 라 다시 보지도 않는다. 결과는
            // 금고도 하수구도 없는 판이 그대로 돌아가는 것 — 이 검사가 막으려던 바로 그것이다.
            //
            // 같은 이유로 NetworkServices 의 NetworkSceneLoaded 도 감싸져 있다.
            try
            {
                reason = _startCheck.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);

                // 통과로 삼지 않는다. 검사가 고장 났으면 시작을 막는 편이 안전하다.
                reason = "시작 조건 검사가 예외를 던졌습니다. 위 예외를 보세요.";
            }

            if (string.IsNullOrEmpty(reason)) { return; }

            // 두 값을 여기서 함께 쓴다. 나뉘면 「막혔다는데 사유가 없다」가 생긴다.
            StartBlocked = true;
            MatchStartBlockReason = reason;

            Debug.LogError($"경기를 시작할 수 없습니다. {reason}", this);
        }

        /// <summary>
        /// 시작 조건 검사를 등록한다. null 이면 통과다.
        /// <c>NetworkServices.RegisterMatchStartCheck</c> 가 넘긴다.
        /// </summary>
        internal void SetStartCheck(Func<string> check) => _startCheck = check;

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

            var next = MatchPhaseRules.ResolveByTime(
                ReplicatedPhase, sessionElapsedSeconds, IsMatchStartBlocked);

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
