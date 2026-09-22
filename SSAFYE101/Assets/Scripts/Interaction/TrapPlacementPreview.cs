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
    //
    // <b>감지 범위의 형상.</b> 실제 발동 트리거는 실물 프리팹의 구(SphereCollider)인데, 그 중심은 부착면에
    // 딱 붙어 있지 않다(레고 (0, 0.3, 0) — 반경 0.54보다 짧아 구가 면을 뚫고 반대편으로 넘어간다). 반대편은
    // 발동에서 제외한다(TrapSurfaceSide.IsInFront). 그래서 UI가 그릴 실제 형상은 「DetectionCenter를 중심으로 한
    // 반경 DetectionRadius의 구에서, Position을 지나고 법선(Rotation * up)에 수직인 평면의 앞쪽만」이다.
    // 반경만 주고 중심을 안 주면 UI가 0.3을 상수로 들게 된다 — 그래서 중심을 월드 좌표로 같이 낸다.
    public readonly struct TrapPlacementPreview
    {
        public readonly bool IsShown;          // 손에 함정이 있고 아바타가 내 것일 때만
        public readonly bool IsValid;          // 초록/빨강
        public readonly bool IsLocked;         // 확정 뒤 2초 진행 중 — 잠긴 자리를 그린다
        public readonly HoldDenyReason Reason; // 빨강의 이유(초록이면 None)
        public readonly TrapKind Kind;
        public readonly Vector3 Position;      // 부착면 위의 설치 지점(함정 실물의 원점)
        public readonly Quaternion Rotation;   // 실물의 자세 — Rotation * Vector3.up 이 부착면 법선
        public readonly float DetectionRadius; // "설치 미리보기에는 함정 외형과 실제 도둑 감지 범위를 함께 표시한다"

        // 실제 발동 트리거 구의 중심(월드). 프리팹 트리거의 로컬 center·스케일을 Rotation으로 돌려 Position에 더한 값.
        public readonly Vector3 DetectionCenter;
        // 부착면 뒤쪽(법선 반대편)은 발동에서 제외된다 — 참이면 UI는 구를 평면(Position, 법선)으로 잘라 앞쪽만 그린다.
        // 평면은 법선 반대 방향으로 TrapSurfaceSide.Tolerance 만큼 여유가 있다(면에 살짝 파묻힌 발도 앞쪽).
        public readonly bool DetectionFrontOnly;

        // 이 함정이 도둑을 잡는 부피 전부(월드). 위의 구도 첫 칸으로 들어 있다 — 이걸 그리면 끝이다.
        //
        // 기존 구 필드(DetectionRadius · DetectionCenter · DetectionFrontOnly)를 남겨 둔 것은 이미 그것을
        // 읽고 있는 쪽을 깨지 않기 위해서다. 둘 중 어느 쪽을 써도 구는 같은 값이다.
        //
        // 빈 배열이 아니라 <b>null 일 수 있다</b>(감춰진 미리보기). Count 를 먼저 보면 된다.
        //
        // <b>받은 배열은 그 프레임에 그리는 용도다.</b> 발행한 배열을 나중에 고치지는 않지만(값이
        // 바뀜면 새 배열을 만든다) 보관해 두면 조준을 옮긴 뒤에도 옛 자리를 그리게 된다.
        public readonly TrapDetectionShape[] Shapes;

        public int ShapeCount => Shapes != null ? Shapes.Length : 0;

        // 면을 없애는 종류(붕괴)에서 <b>꺼질 타일</b>의 발자국(월드, 축 정렬). 붕괴는 밟은 타일 하나를 끄므로 자리를
        // 조준점이 아니라 타일 윗면 중심에 잠그고, UI 는 이 사각형을 타일 위에 그린다(초록/빨강은 IsValid 그대로).
        // 조준한 타일이 유효하지 않으면 가장 가까운 유효 타일로 옮겨 붙으므로 Position·TileCenter 가 조준점과 다를 수 있다.
        // HasTile 이 거짓이면(다른 종류·타일 없음) 두 값은 의미가 없다.
        public readonly bool HasTile;
        // <b>꺼질 묶음</b> 윗면의 중심. <b>Position 과 다를 수 있다</b>(2026-09-20) — 함정은 밟은 타일
        // 하나의 중심에 서는데 묶음은 그 타일의 한쪽 모서리에 붙은 발자국이라, 중심이 반 타일 어긋난다.
        // UI 는 고스트를 <b>이 자리</b>에 그려야 실제 구멍과 맞는다.
        public readonly Vector3 TileCenter;
        public readonly Vector3 TileSize;     // x·z = 타일 한 변, y = 타일 두께

        public Vector3 SurfaceNormal => Rotation * Vector3.up;

        public TrapPlacementPreview(bool isShown, bool isValid, bool isLocked, HoldDenyReason reason, TrapKind kind,
            Vector3 position, Quaternion rotation, float detectionRadius)
            : this(isShown, isValid, isLocked, reason, kind, position, rotation, detectionRadius, position, true, null)
        {
        }

        public TrapPlacementPreview(bool isShown, bool isValid, bool isLocked, HoldDenyReason reason, TrapKind kind,
            Vector3 position, Quaternion rotation, float detectionRadius, Vector3 detectionCenter, bool detectionFrontOnly)
            : this(isShown, isValid, isLocked, reason, kind, position, rotation, detectionRadius, detectionCenter,
                detectionFrontOnly, null)
        {
        }

        public TrapPlacementPreview(bool isShown, bool isValid, bool isLocked, HoldDenyReason reason, TrapKind kind,
            Vector3 position, Quaternion rotation, float detectionRadius, Vector3 detectionCenter, bool detectionFrontOnly,
            TrapDetectionShape[] shapes)
            : this(isShown, isValid, isLocked, reason, kind, position, rotation, detectionRadius, detectionCenter,
                detectionFrontOnly, shapes, false, default, default)
        {
        }

        public TrapPlacementPreview(bool isShown, bool isValid, bool isLocked, HoldDenyReason reason, TrapKind kind,
            Vector3 position, Quaternion rotation, float detectionRadius, Vector3 detectionCenter, bool detectionFrontOnly,
            TrapDetectionShape[] shapes, bool hasTile, Vector3 tileCenter, Vector3 tileSize)
        {
            HasTile = hasTile;
            TileCenter = tileCenter;
            TileSize = tileSize;
            Shapes = shapes;
            IsShown = isShown;
            IsValid = isValid;
            IsLocked = isLocked;
            Reason = reason;
            Kind = kind;
            Position = position;
            Rotation = rotation;
            DetectionRadius = detectionRadius;
            DetectionCenter = detectionCenter;
            DetectionFrontOnly = detectionFrontOnly;
        }

        // 트리거의 로컬 중심(스케일 반영)을 설치 자세로 돌려 월드 중심을 낸다. 실물이 스폰될 때 같은 자세로
        // 놓이므로 실물 트리거의 월드 중심과 같다. 순수 계산이라 EditMode로 고정한다.
        public static Vector3 DetectionCenterOf(Vector3 position, Quaternion rotation, Vector3 triggerLocalCenter) =>
            position + rotation * triggerLocalCenter;

        public static TrapPlacementPreview Hidden => default;
    }
}
