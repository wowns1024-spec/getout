using UnityEngine;

namespace GetOut.Interaction
{
    // 설치된 함정 하나의 표시 상태. 준비 → 활성 → (발동으로) 드러남. 제거되면 목록에서 빠진다.
    public enum PlacedTrapState : byte
    {
        Arming = 0, // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다"
        Armed,      // 발동 가능. 도둑에게는 은닉(목록에도 없다)
        Revealed,   // 한 번 이상 발동해 은닉이 풀렸다(함정은 남는다)
    }

    // 씬의 실물 함정 하나 — 월드 표시(준비 링·아이콘)가 읽는다. 실물 외형·은닉은 기존 실물 View 가 그대로 맡고,
    // 여기는 그 위에 UI 가 얹을 값만 낸다. 은닉 규칙을 같이 적용한다: 도둑 피어의 목록에는 준비된 미발동 함정이
    // 없다(존재가 새면 은닉이 무의미하다). 설치자 본인은 항상 본다.
    public readonly struct PlacedTrapView
    {
        public readonly int PlacementId;
        public readonly TrapKind Kind;
        public readonly Vector3 Position;         // 실물 원점(부착면 위)
        public readonly Quaternion Rotation;      // Rotation * up = 부착면 법선
        public readonly PlacedTrapState State;
        public readonly float ArmingRemainingSeconds; // Arming 일 때만 의미(Host 복제값). 그 밖엔 0
        public readonly float ArmingTotalSeconds;     // 정의의 준비 시간
        public readonly bool IsOwn;               // 내 배우가 설치했다(회수 후보)

        public float ArmProgress01 => State != PlacedTrapState.Arming ? 1f
            : ArmingTotalSeconds <= 0f ? 1f
            : Mathf.Clamp01(1f - ArmingRemainingSeconds / ArmingTotalSeconds);

        public PlacedTrapView(int placementId, TrapKind kind, Vector3 position, Quaternion rotation, PlacedTrapState state,
            float armingRemainingSeconds, float armingTotalSeconds, bool isOwn)
        {
            PlacementId = placementId;
            Kind = kind;
            Position = position;
            Rotation = rotation;
            State = state;
            ArmingRemainingSeconds = armingRemainingSeconds;
            ArmingTotalSeconds = armingTotalSeconds;
            IsOwn = isOwn;
        }
    }
}
