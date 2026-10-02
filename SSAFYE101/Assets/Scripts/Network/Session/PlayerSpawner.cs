using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 플레이어 오브젝트를 스폰하고 디스폰한다. <b>Host 에서만 의미가 있다.</b>
    ///
    /// <para>
    /// <b>경계.</b> "언제" 는 Network 가 정하고 "무엇을 · 어디에" 는 Player 가 정한다.
    /// 프리팹은 <see cref="NetworkServices"/> 의 인스펙터에서 받고,
    /// 자리는 씬에 놓인 <see cref="PlayerSpawnPoint"/> 에서 찾는다.
    /// 이 클래스는 그 둘을 이어 붙이기만 한다.
    /// </para>
    ///
    /// <para>
    /// <b>스폰 위치는 네트워크로 전달되지 않는다.</b> Fusion 문서가 못 박고 있다 —
    /// position·rotation 인자는 스폰하는 쪽에서 인스턴스를 만들 때만 쓰인다.
    /// 다른 피어에게 그 위치가 보이려면 프리팹에 <c>NetworkTransform</c> 이 있어야 한다.
    /// 없으면 전원이 프리팹 기본 위치에 겹쳐 서 있는 것으로 보인다.
    /// <b>그래서 없으면 경고를 남긴다.</b> 겹쳐 보이는 것을 스폰 실패로 오해하기 쉽다.
    /// </para>
    ///
    /// MonoBehaviour 가 아니다. Unity 수명주기가 필요 없고,
    /// <see cref="NetworkServices"/> 가 이미 그 역할을 맡고 있다.
    /// </summary>
    public sealed class PlayerSpawner
    {
        /// <summary>집주인 1 + 도둑 4. 임시 배치의 둘레를 나눌 때만 쓴다.</summary>
        private const int ExpectedPlayerCount = 5;

        /// <summary>임시 배치의 반지름. 서로 보이되 겹치지 않을 정도.</summary>
        private const float FallbackRingRadius = 3f;

        /// <summary>
        /// 임시 배치의 높이. <b>프리팹에서 유도한다.</b> 0 으로 두면 피벗이 캡슐 가운데인
        /// 아바타가 바닥에 반쯤 묻힌다.
        ///
        /// <para>
        /// <b>값을 직접 적지 않는다.</b> 씬에 놓는 지점의 높이 규약과 같은 수인데
        /// 두 벌로 두면 한쪽만 고쳐진다 — 그러면 표식의 기즈모와 이 임시 배치가
        /// 서로 다른 바닥을 가정하게 된다 (S15P21E101-294).
        /// </para>
        ///
        /// <para>
        /// <b>상수였다가 생성자에서 재는 값이 됐다.</b> 캡슐 형상이 브랜치마다 달라서
        /// 한 숫자가 양쪽을 만족할 수 없었다 (S15P21E101-457). <b>여기서는 에셋 경로를
        /// 쓰지 않는다</b> — 스포너는 쓸 프리팹을 이미 들고 있다.
        /// </para>
        ///
        /// <para>
        /// <c>CharacterController</c> 가 없으면 <c>0</c> 이다. 그 경우 아바타의 피벗이
        /// 어디인지 알 방법이 없어서 <b>「띄우지 않는다」가 유일하게 정직한 답</b>이다 —
        /// 임의의 수를 넣으면 그만큼 떠 있거나 묻힌 채로 아무 신호 없이 돈다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>지금은 그 갈래를 타서 <c>0</c> 이고, 그 <c>0</c> 이 마침 맞는 값이다</b>
        /// (KCC 전환, 2026-10-01 확인). KCC 의 캡슐은 피벗에서 위로 서고
        /// (<c>center = height × 0.5</c>) 피벗이 발바닥이므로 띄울 거리가 <c>0</c> 이다.
        /// 옛 <c>CharacterController</c> 도 <c>height 2 · center.y 1</c> 이라 같은 <c>0</c>
        /// 이었다 — <b>규약이 바뀐 적은 없다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>다만 이 코드는 「몰라서 0」과 「재서 0」을 구분하지 못한다.</b> 둘 다 없는
        /// 프리팹이 들어와도 같은 <c>0</c> 이 나오고 아무 신호가 없다. 지금은 비상 경로
        /// (씬에 지점이 하나도 없을 때)에서만 쓰여 손해가 작아 그대로 둔다. 이 값이
        /// 정상 경로로 올라오면 그때는 갈라야 한다.
        /// </para>
        /// </summary>
        private readonly float _fallbackHeight;

        private readonly NetworkObject _prefab;

        /// <summary>그 사람의 확정 역할을 묻는다. 자리를 고를 때만 쓴다.</summary>
        private readonly Func<PlayerRef, FinalRole> _resolveRole;

        /// <summary>
        /// 자리 번호별 사용자. 비어 있으면 <see cref="PlayerRef.None"/> 이다.
        ///
        /// <c>Dictionary</c> 가 아니라 목록인 이유는 <b>빈 자리를 남겨야 하기 때문</b>이다.
        /// 2번이 나가면 그 자리를 비워두고, 다음 사람이 그 자리를 받는다.
        /// 사람 수로 자리를 정하면 나갔다 들어올 때마다 전원이 밀린다.
        /// </summary>
        private readonly List<PlayerRef> _slotOccupants = new List<PlayerRef>(ExpectedPlayerCount);

        /// <summary>
        /// 스폰을 이미 요청한 사람들.
        ///
        /// 스폰이 비동기라 요청과 완료 사이에 틈이 있다. 그 사이에 다시 요청하면
        /// 한 사람이 둘로 보인다. 완료를 기다리는 동안에도 막아야 해서 따로 둔다.
        ///
        /// <para>
        /// <b>이 표시가 탈출자 재스폰 차단을 겸한다.</b> 탈출자는 몸만 내려지고
        /// 이 표시가 남아 <see cref="Spawn"/> 의 <c>_requested</c> 검사에 걸린다
        /// (GAME_RULES: 「탈출하여 월드 오브젝트가 제거된 도둑은 같은 경기 안에서
        /// 다시 스폰하지 않는다」). <b>그래서 이 집합을 지우는 곳은 전부 그 차단을
        /// 여는 곳이다.</b> 넷이다. <b>읽는 곳은 하나다.</b>
        /// </para>
        ///
        /// <code>
        /// 지우는 곳
        ///   NotifySceneChanged     전체    씬 전환.   규칙이 정한 해제 시점이 여기다
        ///   Reset                  전체    방 종료.   ReleaseSpawnState 에서만 불리는데
        ///                                 그 함수가 정상 종료(HandleLobbyExited)와
        ///                                 로비 백엔드 실패(AbandonLobbyBackend) 둘에서 불린다.
        ///                                 둘 다 러너를 내린 뒤라 무해하다
        ///   Despawn                한 명   이탈.      ⚠️ 구멍이다 — 그 함수 설명을 볼 것
        ///   HandleSpawnCompleted   한 명   스폰 실패.  다시 시도해야 하므로 풀리는 것이 맞다
        ///
        /// 읽는 곳
        ///   Spawn 의 _requested 검사   ⚠️ 이 차단의 유일한 방어선이다
        /// </code>
        ///
        /// <para>
        /// <b>위치가 아니라 이름으로 적는다.</b> <see cref="Spawn"/> 의 첫 가드는
        /// <c>IsHost</c> 다 — 「첫 가드」로 적으면 감사하러 온 사람이 그것을 방어선으로
        /// 읽는다 (S15P21E101-284).
        /// </para>
        ///
        /// <para>
        /// <b>읽는 곳이 하나뿐인 이유.</b> <see cref="Spawn"/> 에서 중복을 막는 가드는
        /// 둘인데, <c>TryGetPlayerObject</c> 쪽은 <b>몸이 있는 사람만</b> 잡는다.
        /// <b>탈출 처리 경로는 러너의 디스폰을 직접 불러 몸만 내리므로</b>
        /// (<see cref="Despawn"/> 을 쓰지 않는다 — 그 함수 설명 참고)
        /// 탈출자는 그 가드를 통과한다.
        /// <b>지우는 곳 넷을 다 지켜도 이 한 줄이 바뀌면 차단이 무너진다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>표를 필드에 두는 이유.</b> 다섯 곳 중 하나의 주석에 두면 나머지를 고치는
        /// 사람이 만나지 못한다. 필드에 있으면 어느 곳에서 출발해도 여기로 온다
        /// (S15P21E101-261 리뷰 지적).
        /// </para>
        ///
        /// <para>
        /// <b>이 차단은 전제 셋 위에 서 있다.</b> 하나라도 깨지면
        /// <b>이 표시에 기대지 말고 탈출자를 내리는 쪽에서 다시 판단해야 한다.</b>
        /// 처방은 여기 한 번만 적는다 — 두 곳에 적으면 갈린다.
        /// </para>
        ///
        /// <code>
        /// 언제 지워지나
        ///   경기 중에 네트워크 씬을 다시 로드하지 않는다   레벨 전환·맵 교체가 들어오면 깨진다
        ///   진행 중인 경기에 다시 들어올 수 없다          재연결·참가 차단 완화가 들어오면 깨진다
        ///                                          S15P21E101-235 가 지금 이것을 막고 있다
        ///
        /// 어디에 있나
        ///   Host 가 바뀌지 않는다                     정본이 지금 이것을 막고 있다 —
        ///                                          「이 정책은 재연결이나 Host 이전을
        ///                                           알파에 추가하지 않는다」(GAME_RULES)
        /// </code>
        ///
        /// <para>
        /// <b>셋째는 성질이 다르다.</b> 앞의 둘은 「언제 지워지나」인데 이것은
        /// 「어디에 있나」다 — 이 집합은 <c>[Networked]</c> 가 아니라 <b>Host 프로세스의
        /// 로컬 메모리</b>다. Host 가 바뀌면 새 Host 의 집합이 비어 있어 모든 탈출자가
        /// 다시 스폰 가능해진다. <b>위 「지우는 곳」 어디도 안 거치고 통째로 사라지므로
        /// 그 표로는 잡히지 않는다</b> (S15P21E101-277 리뷰 지적).
        /// </para>
        /// </summary>
        private readonly HashSet<PlayerRef> _requested = new HashSet<PlayerRef>();

        /// <summary>임시 배치 경고를 한 번만 내기 위한 표시. 매 스폰마다 내면 로그가 묻힌다.</summary>
        private bool _fallbackWarned;

        /// <summary>NetworkTransform 경고를 한 번만 내기 위한 표시.</summary>
        private bool _transformWarned;

        /// <summary>
        /// 역할 수신자 경고를 한 번만 내기 위한 표시.
        ///
        /// <b>경고는 역할이 정해진 스폰에서만 낸다.</b> 로비 스폰은 언제나
        /// <see cref="FinalRole.Unassigned"/> 라서, 거기서도 내면 매 판 처음 다섯 줄이
        /// 「역할을 못 넣었다」로 채워진다 — 정작 문제인 경기 씬 줄이 그 사이에 묻힌다.
        /// </summary>
        private bool _roleReceiverWarned;

        /// <summary>
        /// 같은 역할 칸끼리 자리를 맞바꿀 때 쓰는 씨앗. <b>씬이 바뀔 때 한 번만 새로 뽑는다.</b>
        ///
        /// <para>
        /// <b>이 값이 경기 중에 바뀌면 두 사람이 같은 자리에 선다.</b>
        /// <see cref="SpawnAssignment.Assign"/> 이 스폰마다 다시 계산되므로(5명이면 5번),
        /// 계산마다 다른 순서가 나오면 뒤에 오는 사람이 앞사람의 배정과 어긋난다.
        /// 그래서 스폰 경로에서는 읽기만 한다 — 새로 뽑는 곳은
        /// <see cref="NotifySceneChanged"/> 하나다.
        /// </para>
        ///
        /// <para>
        /// <b>복제하지 않는다.</b> 스폰은 Host 에서만 돌고(<see cref="Spawn"/> 의 첫 가드)
        /// 다른 피어는 좌표를 복제로 받으므로, 피어 간에 같은 값일 필요가 없다.
        /// </para>
        /// </summary>
        private int _arrangementSeed = Environment.TickCount;

        /// <param name="prefab">Player 담당이 지정한 플레이어 프리팹.</param>
        /// <param name="resolveRole">
        /// 그 사람의 확정 역할을 돌려주는 함수. 모르면 <see cref="FinalRole.Unassigned"/> 다.
        ///
        /// <b>사전을 받지 않고 함수로 받는다.</b> 역할은 로비에서 정해져 게임 씬으로
        /// 옮겨오는 값이라, 사본을 들면 옮겨온 뒤에도 옛 값을 보게 된다.
        /// <see cref="FusionSessionBackend"/> 가 씬을 <c>Func</c> 로 받는 것과 같은 이유다.
        /// </param>
        /// <exception cref="ArgumentNullException">프리팹이 없으면 스폰할 것이 없다.</exception>
        public PlayerSpawner(NetworkObject prefab, Func<PlayerRef, FinalRole> resolveRole)
        {
            _prefab = prefab != null
                ? prefab
                : throw new ArgumentNullException(nameof(prefab));

            _resolveRole = resolveRole ?? throw new ArgumentNullException(nameof(resolveRole));

            // 프리팹 형상을 한 번 잰다. 스폰마다 다시 재지 않는 이유는 이 인스턴스가
            // 그 프리팹 하나에 묶여 있어서다 — 바뀌면 스포너가 새로 만들어진다.
            var controller = _prefab.GetComponentInChildren<CharacterController>();

            _fallbackHeight = controller != null
                ? PlayerSpawnPoint.PivotHeightFrom(controller.height, controller.center.y)
                : 0f;
        }

        /// <summary>
        /// 지금 접속해 있는 사람 전부를 스폰한다. 이미 스폰된 사람은 건너뛴다.
        ///
        /// <para>
        /// <b>씬 전환이 붙으면 이 메서드를 부르는 자리가 옮겨간다.</b>
        /// 지금은 로비에 들어온 순간에 부르지만, 게임 씬이 생기면
        /// 그 씬을 다 읽은 뒤에 불러야 한다. 옮기는 것은 호출 한 줄이고
        /// 이 안쪽은 그대로다.
        /// </para>
        ///
        /// <para>
        /// 참고 — 스폰된 오브젝트는 씬을 바꾸면 사라진다.
        /// 살리려면 <c>NetworkSpawnFlags.DontDestroyOnLoad</c> 를 넘겨야 한다.
        /// 지금은 넘기지 않는다. 씬 전환 티켓에서 실제로 띄워보고 정한다.
        /// </para>
        /// </summary>
        public void SpawnAll(NetworkRunner runner)
        {
            if (IsHost(runner) == false) { return; }

            foreach (var player in runner.ActivePlayers) { Spawn(runner, player); }
        }

        /// <summary>
        /// 한 사람을 스폰한다. 두 번 불러도 하나만 생긴다.
        /// Host 가 아니면 아무 일도 하지 않는다 — 복제로 받는 쪽이다.
        /// </summary>
        public void Spawn(NetworkRunner runner, PlayerRef player)
        {
            if (IsHost(runner) == false) { return; }

            // 이미 요청했거나 이미 서 있다. 둘 다 확인해야 한다.
            // _requested 는 완료 전을, PlayerObject 는 완료 후를 막는다.
            //
            // 「_requested 검사가 탈출자 재스폰 차단의 유일한 방어선이다.」 탈출자는
            // 몸이 없어 TryGetPlayerObject 검사를 통과한다 — 그 필드 주석의 표를 볼 것.
            if (_requested.Contains(player)) { return; }
            if (runner.TryGetPlayerObject(player, out var existing) && existing != null) { return; }

            WarnIfPrefabCannotReplicateTransform();

            var slot = TakeSlot(player);

            ResolvePose(player, slot, out var position, out var rotation);

            _requested.Add(player);

            // 동기 Spawn 이 아니라 SpawnAsync 를 쓴다.
            // 프리팹이 아직 메모리에 없으면 동기 쪽은 예외를 던진다.
            // 세션을 끊었다 다시 열면 실제로 그렇게 된다 (2026-08-27 로비 백엔드에서 관측).
            //
            // 자리는 인자로만 넘기면 안 되고 onBeforeSpawned 에서 다시 넣어야 한다.
            // 아래 ApplySpawnPose 주석 참고 — 2피어로 확인한 것이다 (2026-08-28).
            runner.SpawnAsync(
                _prefab,
                position,
                rotation,
                player,
                onBeforeSpawned: (spawnRunner, spawned) =>
                {
                    ApplySpawnPose(spawned, position, rotation);
                    ApplySpawnRole(spawned, player);
                },
                onCompleted: operation => HandleSpawnCompleted(operation, player));
        }

        /// <summary>
        /// 스폰될 오브젝트를 실제로 그 자리에 놓는다. <b>스폰이 네트워크에 올라가기 직전에 불린다.</b>
        ///
        /// <para>
        /// <b><see cref="NetworkRunner.SpawnAsync"/> 에 넘긴 position 인자만으로는 자리가 안 잡힌다.</b>
        /// 2피어로 확인했다 (2026-08-28). 캡슐 둘이 프리팹에 저장된 자리
        /// <c>(-3.5, 0, -10)</c> 에 겹쳐 나타났고, 서로 밀어내 1m 쯤 벌어진 채 서 있었다.
        /// 내가 넘긴 원 둘레 좌표는 어디에도 반영되지 않았다.
        /// </para>
        ///
        /// <para>
        /// Fusion 문서가 "position·rotation 은 인스턴스를 만들 때 로컬에서만 쓰인다" 고 하는데,
        /// <c>NetworkTransform</c> 이 네트워크에 실을 초기값을 읽는 시점이 그보다 뒤다.
        /// 이 콜백이 그 사이에 있어서 여기서 넣은 값이 초기값이 된다.
        /// </para>
        ///
        /// <para>
        /// <b><c>CharacterController</c> 는 잠시 꺼야 한다.</b> 켜져 있으면 자기가 위치를
        /// 붙잡고 있어서 <c>transform</c> 에 직접 넣은 값을 되돌린다. 순간이동이
        /// 무시되는 것은 이 컴포넌트의 알려진 성질이다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>지금 아바타에는 <c>CharacterController</c> 가 없다</b>(KCC 전환).
        /// 그래서 위 문단의 처리는 아무 일도 하지 않는다. <b>그래도 자리가 맞는 이유는
        /// KCC 가 이 컴포넌트와 다르게 동작하기 때문이지, 우연이 아니다</b> —
        /// KCC 는 <c>Spawned()</c> 에서 <c>transform.position</c> 을 한 번 읽어 자기
        /// 초기 위치로 삼는다. 이 콜백은 그보다 앞이므로 여기서 넣은 값이 그대로 실린다.
        /// <b>그러니 KCC 를 껐다 켜는 처리를 더 넣을 필요가 없다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>실측으로 확인했다 (2026-10-01).</b> 경기 씬 스폰 세 자리에서 쓴 좌표와
        /// 5초 뒤 좌표를 비교했다 — 둘은 소수점 셋째 자리까지 같았고, 나머지 하나만
        /// <c>+0.030 m</c> 위로 올라갔다(바닥에 묻힌 자리를 KCC 가 밀어낸 것이다).
        /// <b>되돌리는 주체는 없다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>위 문단의 처리를 지우지 않고 남겨 둔다.</b> 이 스포너는 프리팹을 주입받으므로,
        /// <c>CharacterController</c> 를 쓰는 프리팹이 다시 들어올 때 조용히 어긋나지 않게
        /// 하려는 것이다. 지금 프리팹에서는 분기가 타지 않는다.
        /// </para>
        /// </summary>
        private static void ApplySpawnPose(NetworkObject spawned, Vector3 position, Quaternion rotation)
        {
            var controller = spawned.GetComponentInChildren<CharacterController>();

            var wasEnabled = controller != null && controller.enabled;

            if (wasEnabled) { controller.enabled = false; }

            spawned.transform.SetPositionAndRotation(position, rotation);

            if (wasEnabled) { controller.enabled = true; }
        }

        /// <summary>
        /// 스폰될 아바타에 그 사람의 확정 역할을 넣는다.
        /// <b>스폰이 네트워크에 올라가기 직전에 불린다.</b>
        ///
        /// <para>
        /// <b>이 콜백 안이어야 한다.</b> 여기서 넣은 값은 스폰 스냅샷에 실려 모든 피어에
        /// <b>첫 상태</b>로 간다 — 받는 쪽이 <c>Spawned()</c> 에서 바로 읽을 수 있다.
        /// 스폰이 끝난 뒤에 넣으면 그 값이 한 박자 뒤에 도착해서, 그동안 아바타가 틀린
        /// 외형으로 한 프레임 보인다. 2피어로 확인했다 (2026-09-18) — 이 콜백이 돌지 않는
        /// 클라이언트에서도 두 아바타가 서로 다른 값을 정확히 갖고 있었다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>로비 스폰에서는 <see cref="FinalRole.Unassigned"/> 가 들어간다.</b> 역할은
        /// 경기 씬 로드에서 정해지기 때문이다. <b>안 부르는 것이 아니라 그 값으로 부른다</b> —
        /// 받는 쪽이 「아직 안 왔다」와 「이 오브젝트는 역할을 안 갖는다」를 가르지 않아도
        /// 되게 하려는 것이다. 로비 아바타는 경기 씬으로 넘어가지 않고 거기서 새로
        /// 스폰되므로, 그 값이 나중에 채워지는 일은 없다.
        /// </para>
        /// </summary>
        private void ApplySpawnRole(NetworkObject spawned, PlayerRef player)
        {
            var role = _resolveRole(player);

            var receivers = CollectReceivers(spawned);

            ApplyRoleToAll(receivers, role);

            WarnIfNoRoleReceiver(receivers.Count, role, spawned);
        }

        /// <summary>
        /// 스폰되는 <b>이 오브젝트가 직접 들고 있는</b> 수신자만 모은다.
        ///
        /// <para>
        /// <b>자식 중에 다른 <see cref="NetworkObject"/> 가 있으면 건너뛴다.</b>
        /// <c>GetComponentsInChildren</c> 은 그 경계를 모르므로, 거르지 않으면 <b>아직
        /// 스폰되지 않은 남의 네트워크 오브젝트</b>의 복제 상태에 쓰게 된다. 지금 아바타
        /// 프리팹에는 <c>NetworkObject</c> 가 하나뿐이라 걸러도 결과가 같지만, 손에 드는
        /// 물건 같은 것이 중첩으로 붙는 날 조용히 깨지는 자리다 (/code-review 2026-09-18).
        /// </para>
        ///
        /// <para>
        /// <b>비활성 자식까지 본다.</b> 역할로 갈리는 외형은 꺼둔 채 스폰될 수 있다.
        /// </para>
        /// </summary>
        private static List<ISpawnRoleReceiver> CollectReceivers(NetworkObject spawned)
        {
            var found = spawned.GetComponentsInChildren<ISpawnRoleReceiver>(true);

            var owned = new List<ISpawnRoleReceiver>(found.Length);

            for (var i = 0; i < found.Length; i++)
            {
                if (found[i] is Component component == false) { continue; }

                // 자기 자신부터 위로 올라가며 가장 가까운 NetworkObject 를 찾는다.
                // 그것이 지금 스폰되는 오브젝트일 때만 우리 것이다.
                if (component.GetComponentInParent<NetworkObject>(true) != spawned) { continue; }

                owned.Add(found[i]);
            }

            return owned;
        }

        /// <summary>
        /// 받은 수신자 전부에게 같은 역할을 넘긴다.
        ///
        /// <para>
        /// <b>찾는 일과 넣는 일을 가른 이유는 여기가 잴 수 있는 자리이기 때문이다.</b>
        /// 찾는 쪽(<c>GetComponentsInChildren</c>)은 씬과 프리팹이 있어야 돌지만,
        /// 이쪽은 유니티 타입을 받지 않아 표로 잴 수 있다.
        /// </para>
        ///
        /// <para>
        /// 수신자가 없으면 아무 일도 하지 않는다. <b>이 계약이 먼저 들어가고 구현이
        /// 나중에 와도 스폰은 그대로 된다</b> — 없는 것은 실패가 아니라 아직 안 온 것이다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>한 수신자가 던진 예외를 여기서 잡는다.</b> 이 함수는 <c>onBeforeSpawned</c>
        /// 안에서 돌고, 구현은 다른 모듈의 코드다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>스폰이 깨지는 것을 막으려는 것이 아니다 — 그건 안 깨진다.</b>
        /// 리뷰에서 「예외가 새면 <see cref="Spawn"/> 이 찍어둔 <c>_requested</c> 가 남아
        /// 그 사람이 같은 경기 안에서 다시 세워지지 않는다」고 적었는데,
        /// <b>2026-09-18 실측에서 틀린 것으로 나왔다</b> — Fusion 이 자기 콜백 호출부
        /// (<c>InvokeBeforeSpawnedCallbacks</c>) 안에서 예외를 잡고 스폰을 계속한다.
        /// 격리를 뺀 빌드에서도 16ms 뒤에 <c>Spawned</c> 가 돌았고 스폰 실패 로그는 0건이었다.
        /// </para>
        ///
        /// <para>
        /// <b>그래서 이 <c>catch</c> 가 하는 일은 둘이다.</b>
        /// ① Fusion 이 남기는 줄에는 <b>누가 무슨 역할을 받다가 터졌는지가 없다</b> —
        /// 그 줄을 우리가 쓴다.
        /// ② Fusion 이 앞으로도 삼킨다는 보장은 우리 것이 아니다. 버전에 걸린 동작이다.
        /// <b>버티는 근거가 「몸을 못 갖는다」가 아니라는 것을 적어 둔다</b> —
        /// 그 근거로 알고 있으면 다음 사람이 이 자리를 지울 때 엉뚱한 것을 센다.
        /// </para>
        /// </summary>
        public static void ApplyRoleToAll(IReadOnlyList<ISpawnRoleReceiver> receivers, FinalRole role)
        {
            if (receivers == null) { return; }

            for (var i = 0; i < receivers.Count; i++)
            {
                var receiver = receivers[i];

                if (receiver == null) { continue; }

                try
                {
                    receiver.ApplySpawnRole(role);
                }
                catch (Exception exception)
                {
                    // 삼키지 않는다 — 조용히 넘기면 역할이 안 선 이유가 아무 데도 안 남는다.
                    // 다만 이 스폰은 계속 간다. 뒤에 남은 수신자도 받아야 한다.
                    Debug.LogError(
                        $"{receiver.GetType().Name} 이 역할({role})을 받다가 예외를 던졌습니다. " +
                        $"이 아바타의 역할이 서지 않았습니다. 스폰은 그대로 진행합니다.\n{exception}");
                }
            }
        }

        /// <summary>
        /// 역할이 정해졌는데 받을 사람이 없으면 한 번 알린다.
        ///
        /// <para>
        /// <b><see cref="FinalRole.Unassigned"/> 에서는 내지 않는다.</b> 로비 스폰이 언제나
        /// 그 값이라, 거기서도 내면 매 판 처음 다섯 줄이 이 경고로 채워지고 정작 문제인
        /// 경기 씬 줄이 묻힌다. <b>역할이 있는데 못 넣은 것만 결함이다.</b>
        /// </para>
        /// </summary>
        private void WarnIfNoRoleReceiver(int receiverCount, FinalRole role, NetworkObject spawned)
        {
            if (ShouldWarnNoReceiver(receiverCount, role, _roleReceiverWarned) == false) { return; }

            _roleReceiverWarned = true;

            Debug.LogWarning(
                $"스폰된 아바타 '{spawned.name}' 에 {nameof(ISpawnRoleReceiver)} 구현이 없어 " +
                $"역할({role})을 넣지 못했습니다. 역할로 갈리는 외형·체력이 서지 않습니다. " +
                "아바타 컴포넌트가 그 인터페이스를 구현해야 합니다 (Player 담당).",
                spawned);
        }

        /// <summary>
        /// 「받을 사람이 없다」를 알릴 차례인가. <b>조건 셋을 함수로 뺀 자리다.</b>
        ///
        /// <para>
        /// 안에 두면 뒤집혀도 아무 테스트가 안 깨진다 — 로그를 안 세기 때문이다.
        /// <c>Unassigned</c> 가드가 반대로 서면 <b>매 판 로비에서 다섯 줄이 나고
        /// 정작 결함인 경우가 조용해진다</b>. 그 뒤집힘을 표로 잡는다 (/code-review 2026-09-18).
        /// </para>
        /// </summary>
        /// <param name="receiverCount">이 아바타에서 찾은 수신자 수.</param>
        /// <param name="role">넣으려던 역할.</param>
        /// <param name="alreadyWarned">이미 한 번 알렸나. 매 스폰마다 내면 로그가 묻힌다.</param>
        public static bool ShouldWarnNoReceiver(int receiverCount, FinalRole role, bool alreadyWarned)
            => receiverCount == 0
               && role != FinalRole.Unassigned
               && alreadyWarned == false;

        /// <summary>
        /// 나간 사람의 오브젝트를 치운다.
        ///
        /// <b>이것이 빠지면 나간 사람이 그 자리에 그대로 서 있다.</b>
        /// Host 모드에서는 상태 권한이 Host 에게 있어 Fusion 이 알아서 지우지 않는다.
        ///
        /// <para>
        /// <b>탈출 처리 경로는 이 함수를 쓰지 않는다. 그쪽이 일부러 안 쓴다.</b>
        /// 탈출자 아바타를 내리는 쪽(Interaction)은 러너의 디스폰을 직접 불러
        /// <b>몸만 내리고 아래 <c>_requested</c> 표시는 남긴다.</b> 그래야
        /// <see cref="Spawn"/> 의 <c>_requested</c> 검사에 걸려 같은 경기 안에서
        /// 다시 세워지지 않는다
        /// (GAME_RULES: 「탈출하여 월드 오브젝트가 제거된 도둑은 같은 경기 안에서 다시
        /// 스폰하지 않는다」). 이 함수는 표시까지 지우므로 그 차단을 열어버린다.
        /// </para>
        ///
        /// <para>
        /// <b>그래서 이 자리에 「탈출자도 여기로 보내자」 는 정리를 하면 안 된다.</b>
        /// 이탈과 탈출은 겉모습이 같고(몸이 사라진다) 뒤가 반대다 —
        /// 이탈자는 다시 들어오면 세워야 하고, 탈출자는 그 경기 안에서는 세우면 안 된다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 그런데 이탈 경로는 누구에게든 이 함수를 부른다.</b>
        /// <c>NetworkServices.HandlePlayerLeft</c> 가 마지막에 이 함수를 부르므로,
        /// <b>탈출한 도둑이 세션을 떠나면 표시가 지워지고 차단이 열린다.</b>
        /// 위 문단의 약속은 <b>탈출 처리 경로</b>에 대한 것이고, 이탈 경로는 그 밖이다.
        /// </para>
        ///
        /// <para>
        /// <b>지금 증상이 없는 이유는 다른 티켓이다.</b> S15P21E101-235 가 진행 중인
        /// 경기의 참가를 막아 그 사람이 다시 들어올 수 없다 —
        /// <b>이 차단은 235 에 암묵적으로 의존한다.</b> 재연결이 알파 뒤에 들어오거나
        /// 참가 차단이 완화되면 그날 깨진다. 그때 무엇을 해야 하는지는
        /// <c>_requested</c> 필드 주석에 한 번만 적어 두었다.
        /// </para>
        /// </summary>
        public void Despawn(NetworkRunner runner, PlayerRef player)
        {
            FreeSlot(player);
            _requested.Remove(player);

            if (IsHost(runner) == false) { return; }

            if (runner.TryGetPlayerObject(player, out var spawned) == false) { return; }
            if (spawned == null) { return; }

            runner.Despawn(spawned);
        }

        /// <summary>
        /// 씬이 바뀌었다. <b>"이미 세웠다" 는 기억을 지우고, 자리 배치를 새로 뽑는다.</b>
        ///
        /// <para>
        /// 씬을 바꾸면 그전에 스폰한 오브젝트가 사라진다. 그런데 이 클래스는
        /// 두 번 세우지 않으려고 요청 기록을 들고 있어서, 그대로 두면
        /// <b>새 씬에서 아무도 안 세운다.</b> 몸이 없는 채로 게임이 시작된다.
        /// </para>
        ///
        /// <para>
        /// <b>슬롯 번호는 남긴다.</b> 같은 사람이 같은 번호를 유지해야
        /// 씬이 바뀌어도 누가 누구 자리로 가는지가 뒤섞이지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>번호가 가리키는 지점은 반대로 여기서 새로 정해진다</b> —
        /// <c>_arrangementSeed</c> 를 다시 뽑기 때문이다. 그것이 「경기마다 집주인이
        /// 다른 지점에 선다」다 (S15P21E101-308). 슬롯 번호를 남기는 것과 지점을
        /// 다시 뽑는 것은 서로 다른 층이고 둘 다 의도된 것이다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 씨앗을 여기 말고 다른 데서 뽑으면 안 된다.</b> 스폰 경로로 내리면
        /// 스폰마다 값이 달라지고, <see cref="SpawnAssignment.Assign"/> 이 스폰마다
        /// 전체를 재계산하므로 <b>두 사람이 같은 지점에 선다.</b>
        /// 쓰는 곳은 이 메서드 하나이고 스폰 경로는 읽기만 한다 —
        /// <c>_arrangementSeed</c> 필드 주석에 같은 내용이 있다.
        /// </para>
        ///
        /// 혹시 오브젝트가 살아남았더라도 <see cref="Spawn"/> 이
        /// <c>TryGetPlayerObject</c> 로 한 번 더 거르므로 둘로 늘어나지 않는다.
        ///
        /// <para>
        /// <b>규칙이 정한 해제 시점이 여기다.</b> 탈출자는 몸만 내려지고
        /// <c>_requested</c> 표시가 남아 차단되는데(<see cref="Despawn"/> 설명 참고),
        /// 규칙이 정한 해제 시점 둘 — 「전체 경기 종료 후 파티 로비로 복귀」와
        /// 「다음 경기를 시작」 — 이 모두 씬 전환이라서 이 자리가 맞는다.
        /// </para>
        ///
        /// <para>
        /// <b>씬 전환으로 푸는 자리는 하나지만 세우는 자리는 하나가 아니다.</b> 부르는 쪽을 보면
        /// 씬 로드 완료 처리가 이 함수를 부른 <b>같은 블록 안에서 바로 뒤이어</b> 전원을 세우고,
        /// 로비를 세우는 경로에도 같은 호출이 하나 더 있다. 그래서 경기 중에 네트워크 씬을
        /// 다시 로드하는 경로가 생기면 <b>차단이 풀리는 데 그치지 않고 그 자리에서 즉시
        /// 다시 세워진다.</b> 로비를 경기 중에 다시 세우는 경로가 생기면 두 번째 호출도
        /// 같은 성질이 된다(S15P21E101-238).
        /// </para>
        ///
        /// <para>
        /// <b>지우는 곳 넷·읽는 곳 하나와 이 차단이 서 있는 전제 셋은 <c>_requested</c>
        /// 필드 주석에 있다.</b> 다섯 곳 중 하나에 적어 두면 나머지를 고치는 사람이
        /// 못 만난다 (S15P21E101-261·277 리뷰 지적).
        /// </para>
        /// </summary>
        public void NotifySceneChanged()
        {
            _requested.Clear();

            // 새 씬에는 표식이 없을 수 있다. 씬마다 한 번씩은 알려야 한다.
            _fallbackWarned = false;

            // 자리 배치를 새로 뽑는다 — 경기마다 집주인이 다른 지점에 서는 것이 이 한 줄이다.
            // 스폰 경로에서 뽑으면 계산마다 달라져 두 사람이 같은 자리에 선다(-308).
            _arrangementSeed = Environment.TickCount;
        }

        /// <summary>
        /// 방이 끝났다. 자리 배정을 버린다.
        ///
        /// <b>정상 종료만이 아니다.</b> <c>ReleaseSpawnState</c> 가 로비 백엔드를 못 세워
        /// 세션을 닫는 경로에서도 불린다. 둘 다 러너를 내린 뒤라 무해하지만,
        /// <b>이 함수는 탈출자 재스폰 차단을 여는 자리다</b> — <c>_requested</c> 필드 주석 참고.
        ///
        /// 오브젝트는 러너와 함께 사라지므로 여기서 디스폰하지 않는다.
        /// 남는 것은 이 클래스가 들고 있는 자리 정보뿐이고,
        /// 그것을 안 비우면 다음 방에서 첫 사람이 2번 자리부터 시작한다.
        /// </summary>
        public void Reset()
        {
            _slotOccupants.Clear();
            _requested.Clear();
        }

        // ────────────────────────────────────────────────────────────
        //  자리 배정
        // ────────────────────────────────────────────────────────────

        /// <summary>빈 자리를 찾아 준다. 없으면 뒤에 하나 늘린다.</summary>
        private int TakeSlot(PlayerRef player)
        {
            for (var i = 0; i < _slotOccupants.Count; i++)
            {
                if (_slotOccupants[i] == player) { return i; }
            }

            for (var i = 0; i < _slotOccupants.Count; i++)
            {
                if (_slotOccupants[i] != PlayerRef.None) { continue; }

                _slotOccupants[i] = player;
                return i;
            }

            _slotOccupants.Add(player);

            return _slotOccupants.Count - 1;
        }

        private void FreeSlot(PlayerRef player)
        {
            for (var i = 0; i < _slotOccupants.Count; i++)
            {
                if (_slotOccupants[i] != player) { continue; }

                _slotOccupants[i] = PlayerRef.None;
                return;
            }
        }

        // ────────────────────────────────────────────────────────────
        //  자리 위치
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 씬에 놓인 표식을 쓰고, 없으면 원점 둘레에 임시로 흩어 놓는다.
        ///
        /// 스폰이 자주 일어나지 않으므로 캐시하지 않는다.
        /// 캐시하면 씬이 바뀌었을 때 파괴된 <c>Transform</c> 을 들고 있게 되고,
        /// 그 편이 훨씬 찾기 어려운 버그가 된다.
        /// </summary>
        private void ResolvePose(PlayerRef player, int slot, out Vector3 position, out Quaternion rotation)
        {
            var points = UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None);

            if (points.Length > 0)
            {
                Array.Sort(points, CompareSpawnPoints);

                // 정렬 뒤에 같은 역할 칸끼리만 자리를 맞바꾼다(-308). 씨앗이 씬마다 고정이라
                // 이 경기의 스폰 다섯 번이 모두 같은 순서를 본다.
                // 집주인 지점이 하나뿐이면 맞바꿀 상대가 없어 아무 일도 일어나지 않는다.
                SpawnPointShuffle.Apply(
                    points,
                    SpawnPointShuffle.BuildOrder(RolesOf(points), SpawnRole.Homeowner, _arrangementSeed));

                var point = AssignPoint(points, slot);

                position = point.position;
                rotation = point.rotation;

                return;
            }

            BuildFallbackPose(slot, out position, out rotation);
        }

        /// <summary>
        /// 이 자리에 설 사람의 지점을 고른다.
        ///
        /// <para>
        /// <b>세 단으로 물러선다.</b> 씬 배치는 레벨디자인 소관이라, 지점이 덜 놓인 동안에도
        /// 게임이 돌아야 한다.
        /// </para>
        ///
        /// <list type="number">
        ///   <item>그 역할 전용 자리</item>
        ///   <item><see cref="SpawnRole.Any"/> 자리 — 역할 자리가 없거나 다 찼을 때 메운다</item>
        ///   <item>자리 번호로 되돌아가기 — 역할 개념이 아직 안 들어간 씬이 여기 해당한다</item>
        /// </list>
        ///
        /// <para>
        /// <b>혼자 계산하지 않고 앞 사람들부터 다시 배정한다.</b> 역할별로 따로 번호를 세면
        /// 자기 역할 자리가 없을 때 서로 다른 역할이 같은 공용 자리로 내려온다.
        /// 집주인의 "역할 내 0번" 과 도둑의 "역할 내 0번" 이 공용 자리에서 만나는 식이다.
        /// </para>
        ///
        /// <code>
        /// 지점 5개를 전부 Any 로 두면 (2026-09-01 발견)
        ///   집주인  → 공용 0번
        ///   도둑A   → 공용 0번    겹친다
        ///   도둑B   → 공용 1번
        ///                        공용 4번이 빈다
        /// </code>
        ///
        /// <para>
        /// 판정 자체는 <see cref="SpawnAssignment"/> 가 한다. 씬을 모르는 순수 함수라
        /// 테스트가 붙어 있다. 여기서는 지점과 사람을 역할 목록으로 옮겨 넘기기만 한다.
        /// </para>
        ///
        /// <para>
        /// 사람이 다섯이라 매번 다시 계산해도 싸다.
        /// <b>나간 사람의 자리는 건너뛴다.</b> 그래서 경기 도중 누가 나가면 그 뒤 사람들의
        /// 배정이 한 칸씩 당겨진다 — 이미 서 있는 사람이 움직이지는 않지만,
        /// 그 뒤에 들어온 사람이 남의 자리에 겹칠 수 있다. 자리를 기억해두면 막을 수 있는데,
        /// 씬이 바뀌면 파괴된 <c>Transform</c> 을 들고 있게 되어 더 찾기 어려운 버그가 된다.
        /// 5인 경기에서 중도 재입장은 드물어 여기까지 두었다.
        /// </para>
        /// </summary>
        private Transform AssignPoint(PlayerSpawnPoint[] sorted, int slot)
        {
            var pointRoles = RolesOf(sorted);

            var occupants = new FinalRole?[_slotOccupants.Count];

            for (var i = 0; i < _slotOccupants.Count; i++)
            {
                var occupant = _slotOccupants[i];

                occupants[i] = occupant == PlayerRef.None
                    ? (FinalRole?)null
                    : _resolveRole(occupant);
            }

            var assigned = SpawnAssignment.Assign(pointRoles, occupants);
            var index = slot >= 0 && slot < assigned.Length ? assigned[slot] : -1;

            // -1 은 빈 자리거나 지점이 없을 때다. 여기까지 왔다면 지점은 있으므로
            // 앞자리로 세운다. 겹칠 수는 있어도 아무 데도 못 서는 것보다 낫다.
            return index >= 0 ? sorted[index].transform : sorted[0].transform;
        }

        /// <summary>
        /// 지점 배열에서 역할만 뽑는다. <b>순서를 그대로 지킨다</b> — 색인이 곧 자리 번호다.
        /// </summary>
        /// <remarks>
        /// 두 곳이 같은 배열에서 같은 것을 뽑는다 — 자리를 맞바꾸는 쪽과 배정하는 쪽이다.
        /// 한쪽만 고치면 섞은 순서와 배정이 서로 다른 배열을 보게 되므로 한 곳에 둔다.
        /// </remarks>
        private static SpawnRole[] RolesOf(PlayerSpawnPoint[] points)
        {
            var roles = new SpawnRole[points.Length];

            for (var i = 0; i < points.Length; i++) { roles[i] = points[i].Role; }

            return roles;
        }

        /// <summary>
        /// 표식이 없을 때 쓰는 임시 배치. 원점을 둘러싸고 안쪽을 바라본다.
        ///
        /// <b>겹치지 않게 하고 서로 마주 보게 하는 것이 목적이다.</b>
        /// "5명이 서로 보인다" 를 확인하려면 그 두 가지면 된다.
        /// 씬에 표식이 놓이면 이 경로는 다시 쓰이지 않는다.
        /// </summary>
        private void BuildFallbackPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            if (_fallbackWarned == false)
            {
                _fallbackWarned = true;

                Debug.LogWarning(
                    $"{nameof(PlayerSpawnPoint)} 가 씬에 하나도 없습니다. " +
                    "원점 둘레에 임시로 배치합니다. " +
                    $"빈 GameObject 에 {nameof(PlayerSpawnPoint)} 를 붙여 " +
                    $"{ExpectedPlayerCount}개 놓으면 그쪽을 씁니다.");
            }

            var radians = slot * (2f * Mathf.PI / ExpectedPlayerCount);
            var offset = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)) * FallbackRingRadius;

            position = offset + Vector3.up * _fallbackHeight;

            // 안쪽을 본다. offset 이 바깥 방향이므로 뒤집으면 원점 쪽이다.
            rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);
        }

        /// <summary>
        /// 씬에서 찾은 지점을 늘 같은 순서로 세운다.
        ///
        /// <para>
        /// <c>FindObjectsByType</c> 이 돌려주는 순서는 보장되지 않는다. 정렬하지 않으면
        /// 실행할 때마다 사람이 다른 자리에 서서, 자리 문제를 재현하려 할 때 원인을 못 찾는다.
        /// </para>
        ///
        /// <b>판단은 <see cref="SpawnAssignment.ComparePoints"/> 가 한다.</b>
        /// 왜 서로 다른 지점에 0 을 돌려주면 안 되는지도 거기 적혀 있고,
        /// 순수 함수라 테스트가 붙어 있다.
        /// </summary>
        private static int CompareSpawnPoints(PlayerSpawnPoint left, PlayerSpawnPoint right)
            => SpawnAssignment.ComparePoints(
                left.Order, left.name, left.GetInstanceID(),
                right.Order, right.name, right.GetInstanceID());

        // ────────────────────────────────────────────────────────────
        //  뒤처리와 경고
        // ────────────────────────────────────────────────────────────

        private void HandleSpawnCompleted(NetworkSpawnOp operation, PlayerRef player)
        {
            if (operation.IsSpawned == false)
            {
                // 요청 표시를 풀어야 다음 기회에 다시 시도할 수 있다.
                _requested.Remove(player);
                FreeSlot(player);

                Debug.LogError($"플레이어 {player} 를 스폰하지 못했습니다. 상태={operation.Status}");

                return;
            }

            // Fusion 이 들고 있는 "이 사람의 오브젝트" 자리에 넣는다.
            // 나갈 때 이 값으로 찾아 지운다. 우리 쪽에 사전을 따로 두지 않는 이유다.
            operation.Runner.SetPlayerObject(player, operation.Object);
        }

        /// <summary>
        /// 프리팹에 <c>NetworkTransform</c> 이 없으면 알린다.
        ///
        /// 없어도 스폰은 되고 오류도 없다. 다만 <b>다른 피어에게는 전원이
        /// 같은 자리에 겹쳐 보인다.</b> 증상이 "스폰이 안 된다" 처럼 보여서
        /// 원인을 엉뚱한 곳에서 찾게 된다.
        /// </summary>
        private void WarnIfPrefabCannotReplicateTransform()
        {
            if (_transformWarned) { return; }

            _transformWarned = true;

            if (_prefab.GetComponentInChildren<NetworkTRSP>() != null) { return; }

            Debug.LogWarning(
                $"플레이어 프리팹 '{_prefab.name}' 에 NetworkTransform 이 없습니다. " +
                "스폰 위치는 네트워크로 전달되지 않으므로 다른 피어에게는 전원이 겹쳐 보입니다. " +
                "프리팹에 NetworkTransform 을 추가해야 합니다 (Player 담당).",
                _prefab);
        }

        /// <summary>
        /// 러너가 살아 있고 우리가 Host 인가.
        ///
        /// <c>?.</c> 를 쓰지 않는다. 파괴된 러너는 진짜 null 이 아니라
        /// <c>==</c> 오버로드로만 null 처럼 보이기 때문이다.
        /// </summary>
        private static bool IsHost(NetworkRunner runner) => runner != null && runner.IsServer;
    }
}
