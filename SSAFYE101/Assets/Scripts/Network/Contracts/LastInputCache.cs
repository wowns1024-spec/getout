using System.Collections.Generic;
using Fusion;

namespace GetOut.Network
{
    /// <summary>
    /// <b>Host 가 마지막으로 받은 플레이어 입력.</b> 늦게 도착한 입력의 빈자리를 메우는 데 쓴다.
    ///
    /// <para>
    /// Host 는 클라이언트 입력이 그 틱까지 안 오면 <c>GetInput</c> 이 거짓이 되어 그 틱을 <b>입력 없음</b>
    /// (제자리)으로 돌린다. 클라이언트는 자기 입력대로 한 걸음 예측했으니 스냅샷이 오면 그만큼 되감긴다 —
    /// 걷는 내내 간헐적으로 뒤로 잡아당기는 느낌이 그것이다(실기 2026-09-23, Host 본인은 예측이 없어 안 겪는다).
    /// 입력은 대개 직전 틱과 같으므로, 빠진 틱에 직전 입력을 이어 쓰면 되감김이 거의 사라진다
    /// (<see cref="RunnerCallbackRelay.OnInputMissing"/>).
    /// </para>
    ///
    /// <para>
    /// 쓰는 쪽은 아바타의 NetworkBehaviour 가 Host 갈래에서 <c>GetInput</c> 으로 받은 값을 매 틱 적는다.
    /// 러너별로 나눈다 — 에디터 멀티피어에서 러너마다 같은 PlayerRef 가 있다.
    /// </para>
    /// </summary>
    public static class LastInputCache
    {
        // 입력이 안 온 틱 수 — Host 가 마지막 입력을 재사용한 횟수. 잡아당김 원인 가르기용 계측(PlayerMovementController 가 1초마다 찍는다).
        public static int MissingTicks;
        // 입력 공급자(PlayerInputAdapter)가 붙은 러너 — 시선 렌더 적용이 "내 어댑터가 먹이는 러너인가"를 가른다.
        public static NetworkRunner FeedingRunner;

        private static readonly Dictionary<NetworkRunner, Dictionary<PlayerRef, PlayerInputData>> ByRunner =
            new Dictionary<NetworkRunner, Dictionary<PlayerRef, PlayerInputData>>();

        public static void Remember(NetworkRunner runner, PlayerRef player, in PlayerInputData input)
        {
            if (runner == null || player == PlayerRef.None)
            {
                return;
            }
            if (!ByRunner.TryGetValue(runner, out Dictionary<PlayerRef, PlayerInputData> byPlayer))
            {
                byPlayer = new Dictionary<PlayerRef, PlayerInputData>();
                ByRunner[runner] = byPlayer;
            }
            byPlayer[player] = input;
        }

        public static bool TryGet(NetworkRunner runner, PlayerRef player, out PlayerInputData input)
        {
            input = default;
            return runner != null
                   && ByRunner.TryGetValue(runner, out Dictionary<PlayerRef, PlayerInputData> byPlayer)
                   && byPlayer.TryGetValue(player, out input);
        }

        public static void Forget(NetworkRunner runner, PlayerRef player)
        {
            if (runner != null && ByRunner.TryGetValue(runner, out Dictionary<PlayerRef, PlayerInputData> byPlayer))
            {
                byPlayer.Remove(player);
            }
        }

        public static void Clear(NetworkRunner runner)
        {
            if (runner != null)
            {
                ByRunner.Remove(runner);
            }
        }
    }
}
