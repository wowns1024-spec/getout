using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="ILobbyBackend"/> 의 Photon Fusion 구현.
    /// 로비에서 Fusion 타입이 등장하는 유일한 파일이며, 판정은 하지 않는다.
    /// Host 가 <see cref="LobbyCoordinator"/> 로 확정한 결과를 옮기고,
    /// 클라이언트의 요청을 Host 로 보내는 것이 전부다.
    ///
    /// <para><b>무엇을 복제하고 무엇을 RPC 로 보내는가</b></para>
    /// <list type="bullet">
    /// <item>목록·단계·남은 초는 <c>[Networked]</c> 로 복제한다.
    /// 늦게 들어온 사람도 현재 값을 그대로 받아야 하기 때문이다.
    /// RPC 로 하면 이미 지나간 알림을 다시 받을 수 없다.</item>
    /// <item>요청·거절·중단 사유는 RPC 로 한 번만 보낸다 (덩어리 4).
    /// 지나가면 끝나는 일을 복제 상태로 두면 값이 계속 남아 재입장 때 되살아난다.</item>
    /// </list>
    ///
    /// <para><b>이 컴포넌트는 <see cref="NetworkObject"/> 가 있는 오브젝트에 붙는다.</b></para>
    /// Host 가 방을 열 때 스폰하며, 스폰한 피어가 State Authority 를 갖는다.
    /// 즉 <see cref="IsHost"/> 는 곧 "이 오브젝트를 스폰한 쪽인가" 와 같다.
    ///
    /// 다만 <b>권한을 가진 쪽이 누구인지</b>는 그렇게 알 수 없다.
    /// <c>Object.StateAuthority</c> 는 Host 모드에서 <c>PlayerRef.None</c> 을 돌려준다.
    /// 방장의 식별자는 <see cref="HostId"/> 로 따로 복제한다.
    ///
    /// <para><b>함정 — Publish 는 "남에게만" 이 불가능하다</b></para>
    /// <see cref="ILobbyBackend"/> 는 <c>Publish</c> 계열이 다른 피어에게만 가야 한다고 요구한다.
    /// Host 자신에게 되돌아오면 코어가 이미 처리한 것을 두 번 처리하기 때문이다.
    ///
    /// 그런데 <c>[Networked]</c> 는 값을 공유하는 방식이라 "남에게만 보내기" 자체가 없다.
    /// Host 가 값을 쓰면 <b>Host 의 변경 감지에도 그 변경이 잡힌다.</b>
    /// 그래서 요구를 <b>받는 쪽에서</b> 지킨다 — 변경 감지 결과를 코어로 넘기는 것은
    /// State Authority 가 없는 피어에서만 한다 (덩어리 3).
    ///
    /// 보내는 쪽에서 막을 수 없으므로 이 파일의 <c>Publish</c> 들은 값만 쓴다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FusionLobbyBackend : NetworkBehaviour, ILobbyBackend
    {
        /// <summary>
        /// 복제 배열의 정원.
        ///
        /// <c>Capacity</c> 특성은 컴파일 시점 상수만 받으므로 별도 상수로 둔다.
        /// 값을 직접 쓰지 않고 <see cref="LobbyRules.SessionCapacity"/> 에서 가져오므로
        /// 정원이 바뀌어도 두 곳이 어긋나지 않는다.
        /// </summary>
        private const int MaxPlayers = LobbyRules.SessionCapacity;

        // ────────────────────────────────────────────────────────────
        //  복제 상태
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// Host 가 확정한 참가자 목록. 앞에서부터 <see cref="ReplicatedPlayerCount"/> 개만 유효하다.
        ///
        /// <c>NetworkArray</c> 는 길이가 고정이라 인원수를 따로 둔다.
        /// 길이만으로 "몇 명인지" 를 알 수 없기 때문이다.
        /// </summary>
        [Networked, Capacity(MaxPlayers)]
        private NetworkArray<LobbyPlayerNetState> ReplicatedPlayers { get; }

        /// <summary>유효한 앞자리 개수. 0 이면 아직 목록이 오지 않은 것이다.</summary>
        [Networked]
        private int ReplicatedPlayerCount { get; set; }

        [Networked]
        private LobbyPhase ReplicatedPhase { get; set; }

        /// <summary>대기 단계에서는 0 이다.</summary>
        [Networked]
        private int ReplicatedCountdownRemainingSeconds { get; set; }

        /// <summary>
        /// 방장의 <see cref="PlayerId"/> 속값. Host 가 스폰 시점에 채우고 클라이언트는 복제로 받는다.
        ///
        /// <b><c>Object.StateAuthority</c> 를 쓰면 안 된다.</b>
        /// Host 모드에서 권한을 가진 것은 "서버" 이고 서버는 플레이어 번호가 아니라서
        /// <c>PlayerRef.None</c>(RawEncoded 0)이 나온다. 그러면 방장 판정이 아무에게도 맞지 않아
        /// 방을 만든 사람조차 방장으로 안 잡힌다. 2026-08-27 에 실제로 그렇게 나왔다.
        /// </summary>
        [Networked]
        private int ReplicatedHostId { get; set; }

        /// <summary>방장의 식별자. 복제가 도착하기 전에는 <see cref="PlayerId.None"/> 이다.</summary>
        public PlayerId HostId => new PlayerId(ReplicatedHostId);

        /// <summary>
        /// <c>Spawned()</c> 가 끝났는가.
        ///
        /// <b>이 값이 false 인 동안에는 이 객체의 어떤 멤버도 건드리면 안 된다.</b>
        /// 러너는 <c>Spawned()</c> 전에도 이 컴포넌트를 목록에 넣어주기 때문에
        /// <c>GetAllBehaviours</c> 로 먼저 찾을 수 있는데, 그때 <c>[Networked]</c> 속성이나
        /// <c>HasStateAuthority</c> 를 읽으면 InvalidOperationException 이 난다.
        /// 2026-08-27 에 실제로 걸렸다.
        /// </summary>
        public bool IsReady { get; private set; }

        // ────────────────────────────────────────────────────────────
        //  ILobbyBackend — 조회
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 이 피어가 Host 인가.
        ///
        /// 방장 여부를 따로 들고 있지 않고 State Authority 로 판단한다.
        /// 이 오브젝트는 Host 가 스폰하므로 둘은 항상 같고,
        /// 따로 두면 두 값이 어긋나는 순간이 생긴다.
        ///
        /// <b><see cref="IsReady"/> 를 먼저 본다.</b> 디스폰된 뒤에는 <c>HasStateAuthority</c>
        /// 접근 자체가 터진다. 코어는 <c>Tick()</c> 에서 매 프레임 이 값을 읽는데
        /// (<c>LobbyCoordinator.cs:296</c>), 코어가 아직 살아 있고 백엔드만 사라진
        /// 프레임이 존재한다 — Host 이탈이나 연결 끊김이 그렇다.
        /// 그 한 프레임에 터지면 <c>Update</c> 전체가 죽는다.
        /// </summary>
        public bool IsHost => IsReady && HasStateAuthority;

        /// <summary>
        /// 이 피어의 플레이어 ID.
        /// 러너가 아직 붙지 않았거나 스폰이 끝나기 전에는 <see cref="PlayerId.None"/> 이다.
        /// 디스폰된 뒤에도 같다 — <see cref="IsHost"/> 와 같은 이유로 <see cref="IsReady"/> 를 본다.
        /// </summary>
        public PlayerId LocalPlayerId
            => IsReady == false || Runner == null ? PlayerId.None : ToPlayerId(Runner.LocalPlayer);

        // ────────────────────────────────────────────────────────────
        //  ILobbyBackend — Host 가 쓰는 쪽
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// Host 가 확정한 참가자 목록을 복제 배열에 옮긴다.
        ///
        /// 코어가 목록을 바꿀 때마다 통째로 다시 쓴다. 바뀐 항목만 골라 쓰지 않는 이유는
        /// 순서 변경·삭제까지 섞이면 부분 갱신이 더 어긋나기 쉽기 때문이다.
        /// 5명 정원이라 통째로 써도 비용이 문제되지 않는다.
        /// </summary>
        public void PublishPlayers(IReadOnlyList<LobbyPlayerState> players)
        {
            if (players == null) { throw new ArgumentNullException(nameof(players)); }

            // 인터페이스상 Host 에서만 불리지만, 잘못 불려서 조용히 상태가 갈라지는 것보다
            // 아무 일도 하지 않는 편이 낫다. 권한이 없으면 Fusion 이 쓰기를 무시하기도 한다.
            if (IsHost == false) { return; }

            var count = players.Count < MaxPlayers ? players.Count : MaxPlayers;

            for (var i = 0; i < count; i++)
            {
                ReplicatedPlayers.Set(i, LobbyPlayerNetState.From(players[i]));
            }

            // 남은 자리를 비운다.
            //
            // 지금은 안 지워도 증상이 없다. 읽는 쪽이 앞에서부터 인원수만큼만 읽고,
            // 인원이 다시 늘면 그 자리가 새 값으로 덮이기 때문이다.
            //
            // 그래도 지우는 이유는 읽히지 않는 낡은 값을 복제 상태에 남겨두지 않기 위한 것이다.
            // 나중에 배열 전체를 훑는 코드가 생기면 그때 유령이 된다.
            // 다만 지우는 것도 상태 변경이라 한 번은 대역폭을 쓴다. 공짜는 아니다.
            for (var i = count; i < MaxPlayers; i++)
            {
                ReplicatedPlayers.Set(i, default);
            }

            ReplicatedPlayerCount = count;
        }

        /// <summary>
        /// Host 가 확정한 단계와 남은 초를 복제한다.
        ///
        /// 둘을 한 번에 쓰는 이유는 카운트다운 시작이 "단계 변경 + 초 설정" 두 값의 변화라
        /// 따로 쓰면 클라이언트가 중간 상태(카운트다운인데 0초)를 볼 수 있기 때문이다.
        /// </summary>
        public void PublishPhase(LobbyPhase phase, int countdownRemainingSeconds)
        {
            if (IsHost == false) { return; }

            ReplicatedPhase = phase;
            ReplicatedCountdownRemainingSeconds = countdownRemainingSeconds;
        }

        // ────────────────────────────────────────────────────────────
        //  클라이언트가 읽는 쪽 — 변경 감지
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 복제 상태를 넘겨줄 코어. <see cref="Bind"/> 로 물리기 전에는 null 이다.
        ///
        /// 코디네이터를 여기서 만들지 않는 이유는 생성에 필요한 것 중 하나가
        /// "로비를 벗어났음을 세션에 알리는 통로" 이고, 그것은 세션 쪽에만 있기 때문이다.
        /// 백엔드가 세션을 알게 되면 두 계층이 서로를 참조하게 된다.
        /// </summary>
        private LobbyCoordinator _coordinator;

        private ChangeDetector _changes;

        /// <summary>
        /// 코어에 넘길 목록을 담는 재사용 버퍼.
        /// <see cref="LobbyCoordinator.ApplyPlayers"/> 가 원소를 하나씩 자기 목록으로 복사하므로
        /// 넘긴 뒤 이 버퍼를 다시 써도 안전하다. 매 프레임 새 리스트를 만들지 않기 위한 것이다.
        /// </summary>
        private readonly List<LobbyPlayerState> _applyBuffer = new List<LobbyPlayerState>(MaxPlayers);

        /// <summary>
        /// 코어를 물린다. 스폰 이후에 불려도 된다.
        ///
        /// 아직 부르는 곳이 없다. 세션과 로비를 잇는 작업에서 <c>NetworkServices</c> 가 부른다.
        /// </summary>
        public void Bind(LobbyCoordinator coordinator) => _coordinator = coordinator;

        public override void Spawned()
        {
            // copyInitial 을 false 로 둔다. 2피어 테스트에서 확인한 것이다 (2026-08-27).
            //
            // true 는 "지금 값을 기준선으로 삼는다" 는 뜻이다.
            // Client 는 스폰될 때 Fusion 이 현재 상태를 이미 실어서 준다.
            // 그것을 기준선에 넣으면 "바뀐 게 없다" 가 되어 코어에 영영 넘어가지 않는다.
            // Host 보다 늦게 들어오는 것은 모든 Client 이므로 전원이 빈 목록을 본다.
            //
            // false 면 첫 검사에서 전 속성이 "바뀜" 으로 잡혀 도착한 실제 상태가 넘어간다.
            // 기본값이 넘어갈 걱정은 Host 쪽 얘기였는데, Host 는 Render 앞에서 빠져나간다.
            _changes = GetChangeDetector(ChangeDetector.Source.SnapshotFrom, copyInitial: false);

            // 방장이 누구인지는 Host 만 안다. 스폰 시점에 실어 보낸다.
            //
            // 여기서는 LocalPlayerId 를 쓰지 않는다. 그 속성은 IsReady 를 보는데
            // 아직 켜기 전이라 PlayerId.None 을 돌려준다. 안에서는 안전한 것을 이미 알고 있다.
            if (HasStateAuthority) { ReplicatedHostId = ToPlayerId(Runner.LocalPlayer).Value; }

            // 맨 마지막에 켠다. 이 위의 준비가 끝나기 전에 밖에서 쓰면 안 된다.
            IsReady = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            IsReady = false;
            _changes = null;
            _coordinator = null;
        }

        /// <summary>
        /// 복제 상태가 바뀌었으면 코어로 넘긴다.
        ///
        /// <see cref="Render"/> 에서 하는 이유는 이 값들이 화면에 보이는 상태이고,
        /// 스냅샷이 도착하는 시점이 시뮬레이션 틱과 맞지 않기 때문이다.
        /// </summary>
        public override void Render()
        {
            if (IsReady == false || _coordinator == null || _changes == null) { return; }

            // 함정 — Host 는 자기가 쓴 값을 되받지 않는다.
            //
            // ILobbyBackend 는 Publish 계열이 "다른 피어에게만" 가야 한다고 요구하는데,
            // [Networked] 에는 그런 구분이 없다. Host 가 값을 쓰면 Host 의 변경 감지에도 잡힌다.
            //
            // 안내가 두 번 뜨지는 않는다. 코디네이터가 값이 바뀔 때만 이벤트를 내기 때문이다
            // (LobbyCoordinator.SetPhase 487행, RefreshDerived 575~577행).
            //
            // 진짜 이유는 방향이다. Host 에서 진짜 목록은 코디네이터의 _players 이고
            // 복제 배열은 그것을 베낀 사본이다. 사본을 원본에 되먹이면,
            // 스냅샷이 한 틱만 뒤처져도 코어의 진짜 목록이 낡은 값으로 덮인다.
            // Render 는 스냅샷을 읽으므로 방금 쓴 값이 아직 안 보일 수 있다.
            //
            // 보내는 쪽에서 막을 수 없으므로 여기서 막는다.
            if (HasStateAuthority) { return; }

            var playersChanged = false;
            var phaseChanged = false;

            // 한 프레임에 여러 속성이 같이 바뀌므로 플래그로 모았다가 한 번씩만 넘긴다.
            // 목록과 인원수는 항상 같이 바뀌는데, 그때마다 넘기면 코어가 두 번 돈다.
            foreach (var changed in _changes.DetectChanges(this))
            {
                switch (changed)
                {
                    case nameof(ReplicatedPlayers):
                    case nameof(ReplicatedPlayerCount):
                        playersChanged = true;
                        break;

                    case nameof(ReplicatedPhase):
                    case nameof(ReplicatedCountdownRemainingSeconds):
                        phaseChanged = true;
                        break;
                }
            }

            // 목록을 먼저 넘긴다. 코어는 어느 쪽이 먼저 와도 견디도록 되어 있지만,
            // 카운트다운 단계가 먼저 들어오면 아직 낡은 목록으로 권한을 다시 계산한다.
            // 순서를 정해두면 그 한 프레임이 없어진다.
            if (playersChanged) { ApplyReplicatedPlayers(); }

            if (phaseChanged)
            {
                _coordinator.ApplyPhase(ReplicatedPhase, ReplicatedCountdownRemainingSeconds);
            }
        }

        /// <summary>복제 배열의 앞자리를 코어가 아는 타입으로 옮긴다.</summary>
        private void ApplyReplicatedPlayers()
        {
            _applyBuffer.Clear();

            var count = ReplicatedPlayerCount;
            if (count > MaxPlayers) { count = MaxPlayers; }

            for (var i = 0; i < count; i++)
            {
                var replicated = ReplicatedPlayers.Get(i);

                // 빈 자리는 건너뛴다. Id 0 은 PlayerId.None 이라 유효한 참가자가 아니다.
                // 인원수와 배열이 한 틱 어긋나 도착하는 경우를 여기서 흡수한다.
                if (replicated.Id == PlayerId.None.Value) { continue; }

                _applyBuffer.Add(replicated.ToState());
            }

            _coordinator.ApplyPlayers(_applyBuffer);
        }

        // ────────────────────────────────────────────────────────────
        //  한 번만 지나가는 것들 — RPC
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 카운트다운 중단 사유를 다른 피어에게 알린다.
        ///
        /// 이것만은 복제가 아니라 RPC 다. 사유는 "그 순간 한 번" 필요한 값이라
        /// <c>[Networked]</c> 로 두면 값이 계속 남아, 다시 들어온 사람이
        /// 지난 로비의 중단 안내를 보게 된다.
        /// </summary>
        public void PublishCountdownAborted(CountdownAbortReason reason)
        {
            if (IsHost == false) { return; }

            RpcCountdownAborted(reason);
        }

        /// <summary>
        /// <c>Proxies</c> 로 보내고 <c>InvokeLocal</c> 을 끈다.
        ///
        /// 인터페이스가 요구하는 "Publish 는 남에게만" 을 여기서는 지킬 수 있다.
        /// 복제와 달리 RPC 에는 대상을 고르는 기능이 있기 때문이다.
        ///
        /// <b><c>InvokeLocal</c> 기본값이 true 라 끄지 않으면 보낸 쪽에서도 즉시 실행된다.</b>
        /// Host 는 이미 코어가 처리했으므로 안내가 두 번 뜬다.
        /// 대상이 Proxies 인 것과 별개로 동작하므로 둘 다 지정한다.
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies, InvokeLocal = false)]
        private void RpcCountdownAborted(CountdownAbortReason reason)
            => _coordinator?.ApplyCountdownAborted(reason);

        /// <summary>
        /// 요청을 Host 로 보낸다.
        ///
        /// <b>Host 에서는 네트워크를 타지 않고 코어를 곧바로 부른다.</b>
        /// 아래 RPC 는 Sources 를 Proxies 로 선언했으므로, Host 가 부르면 Fusion 이
        /// 전송을 걸러낸다 (RpcSendCullResult.InsufficientSourceAuthority).
        /// 걸러낼 뿐 예외를 던지지 않아 아무 표시도 나지 않는다.
        ///
        /// 이 갈래가 없으면 Host 만 역할 변경도 준비도 시작도 되지 않는다.
        ///
        /// <para>
        /// <b><see cref="IsReady"/> 를 먼저 본다.</b> 아래 두 갈래는 Host 와 클라이언트뿐인데
        /// <b>상태는 셋이다</b> — 디스폰된 뒤가 빠져 있었다.
        /// </para>
        ///
        /// <para>
        /// <b>잰 것과 추론한 것을 갈라 적는다</b> (S15P21E101-126).
        ///
        /// <list type="bullet">
        /// <item>
        /// <b>관측</b> (2026-09-09 2피어): 경기 씬에서 이탈을 부르면 <b>두 피어 모두</b>
        /// <c>Behaviour not initialized: Object not set.</c> 로 터지고, 그 뒤 씬 목록이
        /// 바뀌지 않는다 — 이탈 경로가 멈춰 경기 씬에 갇힌다.
        /// </item>
        /// <item>
        /// <b>추론</b>: 그 본문은 Fusion 의 <c>Object</c> 가 null 일 때 나오고
        /// <b>밟는 경로가 둘</b>이다. <see cref="IsReady"/> 가 거짓이면 <see cref="IsHost"/>
        /// 의 <c>&amp;&amp;</c> 가 단락되어 <c>RpcRequest</c> 안에서 터지고, 참이면
        /// <see cref="IsHost"/> 를 읽는 그 자리에서 터진다. <b>본문이 같아 로그로 가를 수
        /// 없었다.</b>
        /// </item>
        /// <item>
        /// <b>그래서 이 가드는 앞쪽일 때만 듣는다.</b> 뒤쪽이면 이 줄을 통과하고 다음 줄이
        /// 같은 예외를 던진다. <b>호출 순간의 <see cref="IsReady"/> 값은 아직 안 쟀다</b> —
        /// 재현 실측에서 같이 찍어야 이 문단이 확정된다.
        /// </item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// <b>못 보낸 채로 돌아서는 것이 맞다.</b> 이 요청은 통보용이고 응답을 기다리지
        /// 않는다 — <see cref="ILobbyBackend.LeaveSession"/> 설명이 「Host 의 확인을
        /// 기다리지 않는 이유는 … 영영 로비에 갇히기 때문이다」로 적어 둔 그 성질이다.
        /// <b>예외는 그것보다 나쁘다:</b> 코어가 이탈 요청을 먼저 보내고 그다음
        /// <c>LeaveSession</c> 을 부르므로, 여기서 터지면 <b>뒤의 것이 아예 안 불린다.</b>
        /// 러너가 살아남아 경기 씬에 갇힌다.
        /// </para>
        ///
        /// <para>
        /// <b>통보가 사라지지 않는다는 근거에 조건이 붙는다.</b> Host 는 러너가 꺼질 때
        /// 접속 종료로 알게 되는데, 그 러너를 끄는 것이 <see cref="LeaveSession"/> 이고
        /// <b>그 함수는 <c>Runner</c> 가 null 이면 조용히 돌아선다.</b> 이 가드가 요청을
        /// 삼킨 뒤 <c>Runner</c> 까지 null 이면 <c>Shutdown</c> 이 생략되고, 그래도
        /// 코어는 퇴장을 확정한다 — <b>예외는 0 인데 세션에는 붙어 있는 상태</b>가 된다.
        /// 재현 실측에서 「예외 0」만 보지 말고 <b>러너 종료와 남은 피어의 이탈 알림</b>을
        /// 같이 재야 한다.
        /// </para>
        /// </summary>
        public void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready)
        {
            if (IsReady == false) { return; }

            if (IsHost)
            {
                _coordinator?.HandleRequest(LocalPlayerId, kind, preference, ready);
                return;
            }

            RpcRequest(kind, preference, ready);
        }

        /// <summary>
        /// 클라이언트 -> Host.
        ///
        /// 마지막 인자 <see cref="RpcInfo"/> 는 호출할 때 넘기지 않는다. Fusion 이 채운다.
        /// <c>info.Source</c> 가 보낸 사람이며, 이것이 없으면 Host 는 누가 보냈는지 알 수 없다.
        /// 보낸 사람이 자기 ID 를 인자로 실어 보내게 하면 남을 사칭할 수 있다.
        /// </summary>
        [Rpc(RpcSources.Proxies, RpcTargets.StateAuthority, InvokeLocal = false)]
        private void RpcRequest(
            LobbyRequestKind kind,
            RolePreference preference,
            bool ready,
            RpcInfo info = default)
            => _coordinator?.HandleRequest(ToPlayerId(info.Source), kind, preference, ready);

        /// <summary>
        /// 거절을 요청한 사람에게만 보낸다.
        ///
        /// <b>Host 자신의 요청이 거절된 경우는 RPC 를 타지 않는다.</b>
        /// RPC 로 보내면 대상이 자기 자신이라 Fusion 이 전송을 걸러내고
        /// (RpcSendCullResult.TargetPlayerIsLocalButRpcIsNotInvokableLocally),
        /// Host 는 자기 거절을 영영 못 본다.
        ///
        /// 다만 이 갈래는 두 번째 그물이다. <c>LobbyCoordinator.Reject</c> 가
        /// 같은 조건으로 먼저 걸러내므로 지금은 여기까지 도달하지 않는다.
        /// 코어 쪽 갈래가 사라져도 증상이 안 나게 남겨둔다.
        /// </summary>
        public void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason)
        {
            if (IsHost == false) { return; }

            if (target == LocalPlayerId)
            {
                _coordinator?.ApplyRejection(kind, reason);
                return;
            }

            RpcRejection(ToPlayerRef(target), kind, reason);
        }

        /// <summary>
        /// Host -> 지정한 한 명.
        ///
        /// <c>[RpcTarget]</c> 이 붙은 <see cref="PlayerRef"/> 인자를 Fusion 이 수신자로 쓴다.
        /// 이 특성이 없으면 전원에게 가서 남의 거절 안내가 내 화면에 뜬다.
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, InvokeLocal = false)]
        private void RpcRejection(
            [RpcTarget] PlayerRef target,
            LobbyRequestKind kind,
            RequestRejectionReason reason)
            => _coordinator?.ApplyRejection(kind, reason);

        // 「세션을 떠난다」를 여기서 뺐다 (S15P21E101-126).
        //
        // 이 클래스는 로비 씬과 함께 죽는다. 경기 씬으로 넘어간 뒤에는 Runner 가 null 이라
        // 「if (Runner == null) { return; }」로 조용히 돌아섰고, 러너가 살아남았다.
        // 세션을 끄는 통로는 세션 쪽에 두고 코어가 생성자로 받는다.

        // ────────────────────────────────────────────────────────────
        //  식별자 변환
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// <see cref="PlayerRef"/> 를 <see cref="PlayerId"/> 로 옮긴다.
        ///
        /// <c>RawEncoded</c> 를 쓰는 이유는 그 값만 0 을 "없음" 으로 쓰기 때문이다
        /// (Fusion 문서: <c>0=None  -1=MasterClient  &gt;0=PlayerId</c>).
        /// <see cref="PlayerId.None"/> 도 0 이라 그대로 맞아떨어진다.
        ///
        /// <b>0 부터 세는 값을 쓰면 안 된다.</b> 첫 플레이어가
        /// <see cref="PlayerId.None"/> 과 같아져 목록에서 사라진다. 그런 값이 둘 있다.
        ///
        /// <code>
        /// AsIndex            없음 -1, 첫 플레이어 0
        /// PlayerRef.PlayerId 이름이 우리 PlayerId 와 같지만 0 부터 센다
        /// </code>
        ///
        /// 뒤쪽은 Interaction 담당이 실제로 밟았다 — <c>RawEncoded 1</c> 인 플레이어가
        /// <c>PlayerRef.PlayerId</c> 로는 0 이었다 (2026-09-01 실측). 이름이 같아서
        /// 눈으로는 안 걸린다.
        /// </summary>
        internal static PlayerId ToPlayerId(PlayerRef player) => new PlayerId(player.RawEncoded);

        /// <summary>
        /// <see cref="PlayerId"/> 를 <see cref="PlayerRef"/> 로 되돌린다.
        /// 거절을 보낼 대상을 지정할 때 쓴다 (덩어리 4).
        /// </summary>
        internal static PlayerRef ToPlayerRef(PlayerId id) => PlayerRef.FromEncoded(id.Value);

        /// <summary>
        /// 대체 표시 이름 (-491). 영문 형용사+명사+숫자 (예: <c>SwiftFox42</c>).
        ///
        /// <para>
        /// <b>Host 만 부르고, 결과가 <c>LobbyPlayerNetState.DisplayName</c>(NetworkString&lt;_32&gt;)로
        /// 전 피어에 복제되므로 랜덤이어도 모두 같은 이름을 본다.</b> 길이는 최대 ~16자로 32자 안에 든다.
        /// </para>
        /// <para>
        /// 같은 로비 안 중복은 조합 공간(형용사×명사×10000)이 커 확률이 낮다 — 숫자로 최소화한다(5인 ~0.0007%).
        /// 완전 유일이 필요해지면 호출부에서 기존 명부와 대조해 재생성하면 된다(후속).
        /// </para>
        /// <para>
        /// ★ <b>이제 이것은 기본값이 아니라 <c>대체</c>값이다.</b> 피어는 자기 이름을
        /// 접속 토큰에 실어 보내고(<see cref="DisplayNameToken"/>), Host 가 그것을 읽어
        /// 명부에 올린다(<c>NetworkServices.ResolveDisplayName</c>). 이 함수에 오는 경우는
        /// 셋이다 — <b>이름을 못 구한 피어</b>(헤드리스 프로브·Steam 초기화 실패),
        /// <b>못 읽는 토큰</b>, 그리고 <b>Host 아닌 피어에서 지나가는 호출</b>(그 값은 쓰이지 않는다).
        /// </para>
        /// </summary>
        internal static string BuildPlaceholderName()
        {
            string adjective = NameAdjectives[NameRng.Next(NameAdjectives.Length)];
            string noun = NameNouns[NameRng.Next(NameNouns.Length)];
            int number = NameRng.Next(0, 10000);
            return $"{adjective}{noun}{number}";
        }

        private static readonly string[] NameAdjectives =
        {
            "Swift", "Sneaky", "Brave", "Sly", "Quick", "Bold",
            "Witty", "Jolly", "Nimble", "Fierce", "Lucky", "Silent",
        };

        private static readonly string[] NameNouns =
        {
            "Fox", "Badger", "Otter", "Raven", "Wolf", "Hare",
            "Lynx", "Mole", "Owl", "Cat", "Crow", "Toad",
        };

        // System.Random 으로 한정한다 — using UnityEngine 이 있어 그냥 Random 은 모호하다(CS0104).
        private static readonly System.Random NameRng = new System.Random();
    }
}
