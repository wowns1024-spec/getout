namespace GetOut.Core
{
    // 바닥 재질 태그 — Level(씬)과 Player(발소리) 사이의 약속이다 (-483).
    //
    // 문자열은 컴파일러가 검사하지 않으므로 한 곳에 모은다 — 오타를 내면 소리가 조용히 안 맞는다.
    // D가 TagManager에 선언한 넷과 1:1 (2026-09-21, -483).
    //
    // 태그 없는 바닥은 여기 없다. 실내 바닥은 씬에 구워져 있어 태그가 없고,
    // PlayerMovementController가 빈 tag 항목을 그 기본값으로 쓴다.
    public static class FloorTags
    {
        public const string Wood = "Floor_Wood";
        public const string Grass = "Floor_Grass";
        public const string Gravel = "Floor_Gravel";
        public const string Concrete = "Floor_Concrete";
    }
}
