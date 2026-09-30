using System.Collections.Generic;

namespace GetOut.Interaction.Network
{
    // <b>바닥 지오메트리가 바뀌었다</b>는 표시 — 씬마다 세는 번호 하나.
    //
    // 스폰 때 한 번 재고 마는 값들이 있다. 밀가루 감지 기둥(FlourFallColumn)이 그렇다 — 천장에서
    // 아래 바닥까지 레이캐스트해 길이를 정하고, 주석에 「씬 지오메트리가 모든 피어에서 같으므로
    // 같은 답이 나온다」고 적어 두었다. <b>그 전제를 바닥 붕괴가 깬다.</b> 타일이 꺼지면 그 아래로
    // 한 층이 더 열리는데 기둥은 옛 바닥 높이에서 끝난 채라, 밑에층으로 내려간 도둑이 기둥 바깥에
    // 서서 <b>영영 안 걸린다</b>(2026-09-20 사용자 실기: 붕괴 뒤 15초를 기다려도 밀가루가 안 터졌다).
    //
    // 그래서 지형을 바꾸는 쪽이 번호를 올리고, 잰 값을 들고 있는 쪽이 번호가 달라졌으면 다시 잰다.
    // 바꾸는 쪽과 재는 쪽이 서로를 모르게 두는 것이 요점이다 — 나중에 지형을 바꾸는 것이 하나 더
    // 생겨도 번호만 올리면 되고, 다시 재야 할 것이 늘어도 번호만 보면 된다.
    //
    // <b>씬마다 따로 센다.</b> 멀티피어에서는 러너마다 씬이 다르고 붕괴도 각자 일어난다 — 피드들이
    // sceneHandle 로 가르는 것과 같은 이유다(InputFocus·LocalAvatarCamera).
    //
    // 복제하지 않는다. 이것은 「내 씬의 지형이 방금 바뀌었다」는 로컬 사실이고, 다시 잰 결과는
    // 지오메트리에서 나오므로 각 피어가 스스로 같은 답에 도달한다.
    public static class FloorGeometryRevision
    {
        private static readonly Dictionary<int, int> Revisions = new Dictionary<int, int>();

        public static int Of(int sceneHandle) =>
            Revisions.TryGetValue(sceneHandle, out int revision) ? revision : 0;

        // 지형을 바꾼 쪽이 부른다 — 끄든 되살리든 「달라졌다」는 같다.
        public static void Bump(int sceneHandle)
        {
            Revisions[sceneHandle] = Of(sceneHandle) + 1;
        }
    }
}
