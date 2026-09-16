namespace GetOut.Interaction.Network
{
    // 함정 설치 금지 영역을 가진 실물 — "하수구의 사용 위치에는 함정을 직접 겹쳐 설치할 수 없는 최소
    // 설치 금지 영역을 둔다." 금고·자동차도 같은 이유로 둔다(사용자 확정 2026-09-06 밤: 스폰된
    // 금고·하수구·자동차 반경). 설치 지점 측정(TrapSiteProbe)이 지점 근처 콜라이더의 부모에서 이
    // 계약을 찾아, 콜라이더 표면까지의 거리가 여유 이하면 TrapZoneBlocked로 답한다.
    //
    // 반경이 아니라 "콜라이더 표면에서의 여유"인 이유: 자동차처럼 긴 물체는 원점 반경으로 표현이 안 된다.
    public interface ITrapExclusionZone
    {
        // 이 실물의 콜라이더 표면에서 이만큼 안쪽까지가 금지 영역이다(m).
        float TrapExclusionMargin { get; }
    }
}
