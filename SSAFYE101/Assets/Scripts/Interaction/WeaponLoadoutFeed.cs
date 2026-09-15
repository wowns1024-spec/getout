using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 무기·탄약 HUD 를 UI 가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed 와 같다.
    //
    // 발행이 없으면 Hidden 이다 — IsShown 이 거짓이라 UI 는 무기·탄약 HUD 를 감춘다. 아바타가 내려가면
    // 릴레이가 Clear 한다(탈출·체포·씬 변경·연결 해제 전부 그 길이다).
    public static class WeaponLoadoutFeed
    {
        private static readonly Dictionary<int, WeaponLoadout> Loadouts = new Dictionary<int, WeaponLoadout>();

        public static WeaponLoadout Get(int sceneHandle) =>
            Loadouts.TryGetValue(sceneHandle, out WeaponLoadout loadout) ? loadout : WeaponLoadout.Hidden;

        // 입력 권한자 피어의 릴레이가 매 프레임 부른다.
        public static void Publish(int sceneHandle, in WeaponLoadout loadout)
        {
            Loadouts[sceneHandle] = loadout;
        }

        public static void Clear(int sceneHandle)
        {
            Loadouts.Remove(sceneHandle);
        }

        // 테스트·검증 리셋. 정적이라 안 지우면 다음 판까지 살아남는다.
        public static void ClearAll()
        {
            Loadouts.Clear();
        }
    }
}
