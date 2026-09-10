using UnityEngine;

namespace GetOut.Interaction
{
    // 설치 미리보기 상태 — 손에 함정이 있을 때 조준한 자리를 그린다(고스트·감지 반경 링·초록/빨강).
    //
    // 순수 어셈블리에 둔다. 값이 bool·enum·Vector3·Quaternion·float 뿐이라 Fusion을 물지 않는다.
    // Network 어셈블리에 두면 UI가 읽으려고 그것을 참조해야 하고, 그러면 UI 계층에 Fusion 타입이
    // 노출된다(계약 v1 불변조건 3 위반). 계산은 Fusion 쪽(NetworkTrapPlacementAuthority)이 하고
    // UI는 TrapPreviewFeed로 최신값만 읽는다 — 십자선(AimStateFeed)과 같은 분담이다.
    // 설치 미리보기 상태 — 입력 권한자 클라이언트가 매 프레임 계산해 UI(고스트·감지 반경·색)가 읽는다.
    // 판정·위치는 Interaction, 색·아이콘 에셋은 UI(사용자 확정 2026-09-06).
    public readonly struct TrapPlacementPreview
    {
        public readonly bool IsShown;          // 손에 함정이 있고 아바타가 내 것일 때만
        public readonly bool IsValid;          // 초록/빨강
        public readonly bool IsLocked;         // 확정 뒤 2초 진행 중 — 잠긴 자리를 그린다
        public readonly HoldDenyReason Reason; // 빨강의 이유(초록이면 None)
        public readonly TrapKind Kind;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly float DetectionRadius; // "설치 미리보기에는 함정 외형과 실제 도둑 감지 범위를 함께 표시한다"

        public TrapPlacementPreview(bool isShown, bool isValid, bool isLocked, HoldDenyReason reason, TrapKind kind,
            Vector3 position, Quaternion rotation, float detectionRadius)
        {
            IsShown = isShown;
            IsValid = isValid;
            IsLocked = isLocked;
            Reason = reason;
            Kind = kind;
            Position = position;
            Rotation = rotation;
            DetectionRadius = detectionRadius;
        }

        public static TrapPlacementPreview Hidden => default;
    }
}
