using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>물리 질의가 버퍼를 다 썼는지 지켜본다.</b>
    //
    // OverlapBox·Raycast 의 NonAlloc 갈래는 버퍼가 차면 <b>조용히 자른다</b> — 예외도 경고도 없고
    // 반환값이 버퍼 크기와 같아질 뿐이다. 그리고 잘린 목록은 <b>가까운 순이 아니다</b>. 그래서
    // 「가장 가까운 것을 고르는」 코드조차 후보가 통째로 빠지면 엉뚱한 답을 내고, 무엇이 빠질지는
    // 피어마다 다를 수 있다.
    //
    // 실제로 두 번 당했다 — 설치 간격 검사가 64 에서 포화돼 <b>겹설치가 통과</b>했고(2026-09-20),
    // 천장 통과 목록이 32 에서 포화돼 <b>널빤지에 걸렸다</b>. 둘 다 버퍼를 키워 막았지만, 맵이
    // 커지면 언제든 다시 찬다. 그때 화면만 보고는 절대 못 찾는다.
    //
    // 그래서 <b>포화 자체를 한 번 알린다.</b> 자리마다 한 번만 — 매 프레임 도는 질의라 그대로 두면
    // 콘솔이 잠긴다. 고칠 방법은 언제나 같다: 그 자리의 버퍼를 키운다.
    public static class PhysicsBufferWatch
    {
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>질의 결과가 버퍼를 꽉 채웠으면 한 번 경고한다. 채운 그대로 돌려주므로 호출부에 끼워 쓴다.</summary>
        public static int Check(int count, int capacity, string where)
        {
            if (count >= capacity && Warned.Add(where))
            {
                Debug.LogWarning(
                    $"[물리 버퍼 포화] {where} — 질의가 {capacity} 칸을 다 썼다. 결과가 잘렸고 무엇이 빠졌는지는 정해지지 않는다. 버퍼를 키워야 한다.");
            }
            return count;
        }
    }
}
