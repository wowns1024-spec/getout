using UnityEngine;

namespace GetOut.Interaction
{
    // 설치 표면의 어느 쪽에 있는 몸인가.
    //
    // 함정의 감지 구는 부착면에 딱 맞춰 놓이지 않는다 — 프리팹의 트리거 구가 반경보다 짧은 오프셋으로
    // 놓여 있으면 구가 표면을 뚫고 반대편으로 넘어간다. 실측(2026-09-10): 레고는 반경 0.54에 오프셋
    // 0.30이라 표면을 0.24m 넘고, 그 자리 윗층 바닥 두께가 0.20m였다. 1층 천장에 붙인 레고가
    // 2층 바닥 위로 0.04m 올라와 2층에서 밟혔다. 슬라임은 반경 1.38 · 오프셋 0.30이라 1.08m를 넘는다.
    //
    // 구 기하를 고치면 이번엔 바닥 설치에서 발을 못 잡을 위험이 생긴다(구가 바닥에 접하기만 한다).
    // 그래서 구는 그대로 두고 "반대편 몸은 안 센다"를 판정에 넣는다 —
    // "부착 대상 표면과 맞닿는 부분을 제외한 함정 감지 범위"라는 문장이 이미 요구하던 것이다.
    public static class TrapSurfaceSide
    {
        // 표면에 발이 살짝 파묻히거나 콜라이더가 면에 딱 붙는 경우를 앞쪽으로 남기는 여유(m).
        public const float Tolerance = 0.02f;

        // 몸의 경계 상자에서 법선 방향으로 가장 앞선 꼭짓점이 평면 앞이면 앞쪽이다.
        // 가장 앞선 점을 쓰는 이유는 "몸의 일부라도 이쪽 방에 있으면 밟은 것"이기 때문이다 —
        // 중심으로 재면 문턱에 걸친 몸이 통째로 빠진다.
        public static bool IsInFront(Vector3 surfacePoint, Vector3 surfaceNormal, Bounds body)
        {
            return IsInFront(surfacePoint, surfaceNormal, body, Tolerance);
        }

        public static bool IsInFront(Vector3 surfacePoint, Vector3 surfaceNormal, Bounds body, float tolerance)
        {
            if (surfaceNormal.sqrMagnitude < 1e-6f)
            {
                return true; // 법선이 없으면 가릴 근거가 없다 — 예전대로 센다
            }

            Vector3 extents = body.extents;
            Vector3 frontMost = body.center + new Vector3(
                surfaceNormal.x >= 0f ? extents.x : -extents.x,
                surfaceNormal.y >= 0f ? extents.y : -extents.y,
                surfaceNormal.z >= 0f ? extents.z : -extents.z);

            return Vector3.Dot(frontMost - surfacePoint, surfaceNormal) > -tolerance;
        }
    }
}
