using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 설치 미리보기를 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed와 같다.
    //
    // 발행이 없거나 손에 함정이 없으면 Hidden이다(IsShown 거짓) — UI는 그때 고스트를 감춘다.
    // 지금은 우리 임시 고스트(TrapPlacementPreviewView)가 대신 그리고 있고, UI가 실물을 붙이면
    // 설치 어댑터의 _attachPlaceholderPreview 를 끈다.
    public static class TrapPreviewFeed
    {
        private static readonly Dictionary<int, TrapPlacementPreview> Previews =
            new Dictionary<int, TrapPlacementPreview>();

        public static TrapPlacementPreview Get(int sceneHandle) =>
            Previews.TryGetValue(sceneHandle, out TrapPlacementPreview preview) ? preview : TrapPlacementPreview.Hidden;

        public static void Publish(int sceneHandle, in TrapPlacementPreview preview)
        {
            Previews[sceneHandle] = preview;
        }

        public static void Clear(int sceneHandle)
        {
            Previews.Remove(sceneHandle);
        }

        public static void ClearAll()
        {
            Previews.Clear();
        }
    }
}
