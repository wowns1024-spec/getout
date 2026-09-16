using UnityEngine;

namespace GetOut.Interaction
{
    // 감지 형상 하나의 모양.
    public enum TrapDetectionShapeKind : byte
    {
        Sphere = 0,
        Box,
        Capsule,
    }

    // 함정 하나가 도둑을 감지하는 부피 하나 — UI 의 설치 미리보기가 그대로 그린다.
    //
    // <b>왜 목록으로 내나.</b> 예전 계약은 구 하나뿐이었다(DetectionRadius). 그런데 주먹 기계는
    // 벽에서 튀어나오는 <b>박스</b>가, 밀가루는 천장에서 바닥까지 내려오는 <b>캡슐</b>이 루트의 구와
    // 별도로 감지에 참여한다. 종류마다 전용 필드를 더하면(PunchBoxSize, FlourColumnLength …)
    // 함정이 하나 늘 때마다 계약이 바뀌고 그것은 두 파트의 MR 이 같이 도는 일이 된다.
    // 형상 목록이면 새 함정이 박스 둘을 달고 와도 계약은 그대로다.
    //
    // <b>값은 월드다.</b> 기존 DetectionCenter 가 이미 월드라 같은 어휘로 맞췄다 — 읽는 쪽이
    // 설치 자세와 합성할 필요가 없다. 미리보기는 매 프레임 새로 발행되므로 조준을 옮기면 값도 따라온다.
    // 로컬로 주면 밀가루 기둥에서 어긋난다 — 그 기둥은 함정 자세를 따르지 않고 <b>월드 아래</b>로 선다
    // (기울어진 천장에서도 사람이 서는 바닥은 수평이라서다).
    public readonly struct TrapDetectionShape
    {
        public readonly TrapDetectionShapeKind Kind;

        // 부피의 중심(월드).
        public readonly Vector3 Center;

        // 부피의 자세(월드). 구는 의미가 없으므로 항등이다.
        public readonly Quaternion Rotation;

        // 구: x = 반지름.
        // 박스: x·y·z = <b>전체 크기</b>(반쪽이 아니다).
        // 캡슐: x = 반지름, y = 전체 높이(양 끝 반구를 포함한 유니티 CapsuleCollider.height 규약).
        //       축은 Rotation 의 로컬 Y 다.
        public readonly Vector3 Size;

        public TrapDetectionShape(TrapDetectionShapeKind kind, Vector3 center, Quaternion rotation, Vector3 size)
        {
            Kind = kind;
            Center = center;
            Rotation = rotation;
            Size = size;
        }

        public static TrapDetectionShape Sphere(Vector3 center, float radius) =>
            new TrapDetectionShape(TrapDetectionShapeKind.Sphere, center, Quaternion.identity, new Vector3(radius, radius, radius));

        public static TrapDetectionShape Box(Vector3 center, Quaternion rotation, Vector3 size) =>
            new TrapDetectionShape(TrapDetectionShapeKind.Box, center, rotation, size);

        // 축은 rotation 의 로컬 Y. 높이는 양 끝 반구를 포함한 전체 길이다.
        public static TrapDetectionShape Capsule(Vector3 center, Quaternion rotation, float radius, float height) =>
            new TrapDetectionShape(TrapDetectionShapeKind.Capsule, center, rotation, new Vector3(radius, height, 0f));

        public float Radius => Size.x;

        // 캡슐의 몸통 길이(반구 둘을 뺀 것). 높이가 지름보다 짧으면 0 이다 — 유니티도 그때는 구가 된다.
        public float CapsuleBodyLength => Mathf.Max(0f, Size.y - Size.x * 2f);
    }
}
