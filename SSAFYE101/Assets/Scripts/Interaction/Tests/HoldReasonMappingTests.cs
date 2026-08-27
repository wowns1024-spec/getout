using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 거부→취소 변환의 전 갈래 고정. 어댑터가 아니라 코어에 있으므로
    // 아직 네트워크화되지 않은 기믹의 사유(구조·탑승)도 여기서 검증된다.
    public class HoldReasonMappingTests
    {
        private static HoldCancelReason Map(
            HoldDenyReason reason,
            IncapacitationKind incapacitation = IncapacitationKind.None) =>
            HoldReasonMapping.ToCancelReason(reason, incapacitation);

        [Test]
        public void TooFar_MapsToOutOfRange()
        {
            Assert.AreEqual(HoldCancelReason.OutOfRange, Map(HoldDenyReason.TooFar));
        }

        // 상태이상은 스냅샷의 종류로 복원한다 — 수면(좌석 유지)과 기절(강제 하차)을
        // 구분해야 하는 소비자가 있기 때문 (자동차 승계)
        [Test]
        public void Incapacitated_RestoresKind()
        {
            Assert.AreEqual(
                HoldCancelReason.Sleep,
                Map(HoldDenyReason.ActorIncapacitated, IncapacitationKind.Asleep));
            Assert.AreEqual(
                HoldCancelReason.Stunned,
                Map(HoldDenyReason.ActorIncapacitated, IncapacitationKind.KnockedOut));
            Assert.AreEqual(
                HoldCancelReason.Incapacitated,
                Map(HoldDenyReason.ActorIncapacitated, IncapacitationKind.Disabled));
        }

        // "6분 시점 미완료 상호작용 즉시 취소" — 시간 창 사유는 마감 취소 하나로 모인다
        [Test]
        public void EscapeWindowReasons_MapToEscapeClosed()
        {
            Assert.AreEqual(HoldCancelReason.EscapeClosed, Map(HoldDenyReason.EscapeClosed));
            Assert.AreEqual(HoldCancelReason.EscapeClosed, Map(HoldDenyReason.EscapeNotOpen));
        }

        // 대상은 멀쩡한데 배우의 자격이 사라진 경우 — TargetInvalid와 구분해야
        // "탑승 유지·재시도 가능" 안내가 성립한다
        [Test]
        public void EligibilityReasons_MapToEligibilityLost(
            [Values(HoldDenyReason.NotAboard, HoldDenyReason.NoDepartureAuthority,
                    HoldDenyReason.MissingEquipment, HoldDenyReason.ActorRestrained)]
            HoldDenyReason reason)
        {
            Assert.AreEqual(HoldCancelReason.EligibilityLost, Map(reason));
        }

        // 대상 쪽 사정으로 무의미해진 홀드
        [Test]
        public void TargetSideReasons_MapToTargetInvalid(
            [Values(HoldDenyReason.TargetAlreadyUsed, HoldDenyReason.TargetNotRestrained,
                    HoldDenyReason.TargetNotKnockedOut, HoldDenyReason.TargetAlreadyRestrained,
                    HoldDenyReason.TargetKnockoutTooShort)]
            HoldDenyReason reason)
        {
            Assert.AreEqual(HoldCancelReason.TargetInvalid, Map(reason));
        }
    }
}
