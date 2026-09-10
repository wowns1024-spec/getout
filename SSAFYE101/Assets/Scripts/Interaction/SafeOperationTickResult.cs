namespace GetOut.Interaction
{
    // 조작 중인 배우를 매 틱 재검사한 결과.
    //
    // 사유 하나로는 세 상황이 구분되지 않아 별도 값으로 나눈다 — 조작 유지, 조건이
    // 깨져 끊김, 그리고 금고가 열려 끝남. 특히 마지막은 취소가 아니라 성공이다.
    // 사유 하나로 답하면 방금 금고를 연 도둑에게 "이미 열려서 조작이 취소됨"이라는
    // 문구가 나간다.
    public enum SafeOperationTickResult
    {
        NotOperator = 0, // 이 배우는 조작자가 아니다 — 아무 일도 하지 않았다
        Operating,       // 조작 유지
        Cancelled,       // 조건이 깨져 권한이 해제됐다 (사유가 함께 나온다)
        Completed,       // 금고가 열려 조작이 끝났다 (취소 아님)
    }
}
