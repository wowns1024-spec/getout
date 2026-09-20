using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 무기·탄약 HUD 를 UI 가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed 와 같다.
    //
    // 발행이 없으면 Hidden 이다 — IsShown 이 거짓이라 UI 는 무기·탄약 HUD 를 감춘다. 아바타가 내려가면
    // 릴레이가 Clear 한다(탈출·체포·씬 변경·연결 해제 전부 그 길이다).
    //
    // <b>게시자 소유권.</b> 같은 씬에서 옛 릴레이의 정리(Despawned)가 새 릴레이의 게시 뒤에 오면 새 값이
    // 한 프레임 지워진다. 게시자를 같이 받아 Clear 는 마지막 게시자와 같을 때만 지운다 — 게시자를 안 넘긴
    // 발행·정리는 소유자가 없는 것으로 보고 옛 방식대로 무조건 지운다(테스트·단독 검증용).
    public static class WeaponLoadoutFeed
    {
        private static readonly Dictionary<int, WeaponLoadout> Loadouts = new Dictionary<int, WeaponLoadout>();
        private static readonly Dictionary<int, object> Publishers = new Dictionary<int, object>();

        public static WeaponLoadout Get(int sceneHandle) =>
            Loadouts.TryGetValue(sceneHandle, out WeaponLoadout loadout) ? loadout : WeaponLoadout.Hidden;

        public static void Publish(int sceneHandle, in WeaponLoadout loadout) => Publish(sceneHandle, in loadout, null);

        // 입력 권한자 피어의 릴레이가 매 프레임 부른다. publisher 는 그 릴레이 자신이다.
        public static void Publish(int sceneHandle, in WeaponLoadout loadout, object publisher)
        {
            Loadouts[sceneHandle] = loadout;
            FeedOwnership.Record(Publishers, sceneHandle, publisher);
        }

        public static void Clear(int sceneHandle) => Clear(sceneHandle, null);

        // 마지막 게시자와 같을 때만 지운다. 남(옛 릴레이)의 늦은 정리는 새 값을 건드리지 않는다.
        public static void Clear(int sceneHandle, object publisher)
        {
            if (!FeedOwnership.MayClear(Publishers, sceneHandle, publisher))
            {
                return;
            }
            Loadouts.Remove(sceneHandle);
            Publishers.Remove(sceneHandle);
        }

        // 테스트·검증 리셋. 정적이라 안 지우면 다음 판까지 살아남는다.
        public static void ClearAll()
        {
            Loadouts.Clear();
            Publishers.Clear();
        }
    }
}
