using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 설치 미리보기를 UI가 읽는 자리. 정적·씬 핸들 키인 이유는 AimStateFeed와 같다.
    //
    // 발행이 없으면 Hidden이다 — IsShown이 거짓이라 UI는 고스트를 감춘다.
    //
    // <b>임시 원반 억제.</b> UI 고스트가 오기 전까지는 어댑터가 얇은 원반(TrapPlacementPreviewView)을 자리표시로
    // 그린다. UI 고스트가 켜지면 둘이 겹치므로 UI가 여기에 「내가 그린다」를 알리고, 원반은 그 동안 숨는다.
    // 컴포넌트를 끄거나 지우는 길을 UI에 주지 않는 이유: 원반은 아바타(Player 프리팹)에 붙어 있고 정리 순서가
    // 어댑터 것이라, UI가 건드리면 소유권이 갈린다. 플래그는 씬 핸들 키다 — 멀티피어에서 피어마다 UI가 따로 있다.
    public static class TrapPreviewFeed
    {
        private static readonly Dictionary<int, TrapPlacementPreview> Previews =
            new Dictionary<int, TrapPlacementPreview>();
        private static readonly HashSet<int> PlaceholderSuppressed = new HashSet<int>();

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

        // UI 고스트가 켜질 때 true, 꺼질 때(OnDisable·파괴) false. 어댑터의 임시 원반이 이 값을 매 프레임 보고 숨는다.
        // UI 가 끄지 않고 사라지면 원반이 영영 안 돌아온다 — OnDisable 에서 반드시 false 를 보낼 것.
        public static void SuppressPlaceholder(int sceneHandle, bool suppressed)
        {
            if (suppressed)
            {
                PlaceholderSuppressed.Add(sceneHandle);
            }
            else
            {
                PlaceholderSuppressed.Remove(sceneHandle);
            }
        }

        public static bool IsPlaceholderSuppressed(int sceneHandle) => PlaceholderSuppressed.Contains(sceneHandle);

        public static void ClearAll()
        {
            Previews.Clear();
            PlaceholderSuppressed.Clear();
        }
    }
}
