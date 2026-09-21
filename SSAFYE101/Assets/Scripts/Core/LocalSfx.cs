using System.Collections.Generic;


namespace GetOut.Core
{
    /// 피어(씬)별 ISfxPlayer 등록소. SoundManager가 Publish, 아바타(발소리 등)가 TryGet (-477).
    /// static 금지 원칙(-91)은 SoundManager에 적용되는 것 — Core의 씬 핸들 키 계약은 -249·-363과 같은 예외.
    /// 조회 시점: SoundManager Awake 이후 언제든. Multi-Peer로 러너 씬에 옮겨진 뒤에는 첫 Update 뒤 새 씬 핸들로 조회 가능.
    /// 그 사이 TryGet이 false면 그 발소리 한 번은 조용히 버린다 — 다음 걸음에 다시 물으면 된다.
    public static class LocalSfx
    {
        private static readonly Dictionary<int, ISfxPlayer> players = new();

        public static bool TryGet(int sceneHandle, out ISfxPlayer player)
        {
            if (players.TryGetValue(sceneHandle, out ISfxPlayer p))
            {
                player = p;
                return true;
            }
            player = null;
            return false;
        }
        public static void Publish(int sceneHandle, ISfxPlayer player)
        {
            players[sceneHandle] = player;
        }
        public static void Clear(int sceneHandle, ISfxPlayer player)
        {
            if (!players.TryGetValue(sceneHandle, out ISfxPlayer p)) return;
            if (!ReferenceEquals(p, player)) return;   // 남의 등록을 지우지 않는다 — 씬 재로드로 새 SoundManager가 게시한 뒤 옛 것의 늦은 OnDestroy가 올 수 있다
            players.Remove(sceneHandle);
        }
        public static void ResetForTests()
        {
            players.Clear();
        }
    }
}
