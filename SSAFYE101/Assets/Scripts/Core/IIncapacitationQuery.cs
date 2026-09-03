namespace GetOut.Core
{
    public interface IIncapacitationQuery
    {
        // TODO: TryGetIncapacitation(out IncapacitationKind kind)
        //       false = None(상태 없음). true일 때만 kind 유효
        bool TryGetIncapacitation(out IncapacitationKind kind);

        // TODO: TryGetKnockoutRemaining(out float remainingSeconds)
        //       kind == KnockedOut일 때만 true (Asleep/Disabled는 false)
        //       무한 지속이면 float.PositiveInfinity (sentinel -1을 밖으로 흘리지 않기)
        bool TryGetKnockoutRemaining(out float remainingSeconds);
        // TODO: 각 멤버에 XML 주석 — false의 의미, 프록시 복제 지연 명시 (계약 문서 역할)

    }
}