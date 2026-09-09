namespace GetOut.Interaction
{
    // 자발적 내려놓기 요청이 거부된 사유.
    public enum MoneyBagDropDenyReason
    {
        None = 0,
        NotCarrier,    // 들고 있지 않은 캐릭터의 요청
        NoValidGround, // "유효한 위치를 확보할 수 없으면 요청을 거부하고 운반 상태를 유지한다"
    }
}
