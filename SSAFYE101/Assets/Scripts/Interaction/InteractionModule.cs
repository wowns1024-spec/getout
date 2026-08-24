namespace GetOut.Interaction
{
    // Interaction 모듈 어셈블리 마커.
    // 스크립트가 하나도 없으면 asmdef가 컴파일되지 않아 테스트 어셈블리 참조가 깨지므로 자리를 잡아둔다.
    // 실제 상호작용 규칙 타입은 후속 Task에서 이 어셈블리에 추가한다.
    public static class InteractionModule
    {
        public const string Name = "GetOut.Interaction";
    }
}
