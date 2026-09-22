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

        /// <summary>
        /// <b>지금 걸린 상태이상</b>의 남은 시간. 종류를 가리지 않는다 — 수면·행동 불가·기절 전부 답한다.
        ///
        /// <para>
        /// <b>왜 TryGetKnockoutRemaining 과 따로인가.</b> 그쪽은 이름과 달리 <b>규칙의 판정식</b>으로 쓰인다 —
        /// 「기절한 도둑에게만 케이블타이」가 그 참/거짓으로 결정된다(CableTieRestrainRule·
        /// NetworkRestraintAuthority). 거기에 수면·행동 불가까지 참으로 만들면 테이저 맞은 도둑이 포박된다.
        /// 그래서 <b>판정용은 그대로 두고 표시용을 따로 낸다.</b>
        /// </para>
        ///
        /// <para>
        /// 상태가 없으면(None) 거짓. 무한 지속이면 <see cref="float.PositiveInfinity"/> — sentinel(-1)을
        /// 밖으로 흘리지 않는다. 화면이 ∞ 를 그리지 않는 것은 UI 쪽 판단이다.
        /// </para>
        /// </summary>
        bool TryGetIncapacitationRemaining(out float remainingSeconds);
        // TODO: 각 멤버에 XML 주석 — false의 의미, 프록시 복제 지연 명시 (계약 문서 역할)

    }
}