using NUnit.Framework;
using GetOut.Core;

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
        private static readonly HoldDenyReason[] EligibilityReasons =
        {
            HoldDenyReason.NotAboard,
            HoldDenyReason.NoDepartureAuthority,
            HoldDenyReason.MissingEquipment,
            HoldDenyReason.ActorRestrained,
            HoldDenyReason.OutOfTraps,
            HoldDenyReason.TrapSlotFull,
            HoldDenyReason.NotTrapOwner,
            HoldDenyReason.NotSafeOperator,
            HoldDenyReason.CarryingMoneyBag,
        };

        // 대상 쪽 사정으로 무의미해진 홀드
        private static readonly HoldDenyReason[] TargetSideReasons =
        {
            HoldDenyReason.TargetAlreadyUsed,
            HoldDenyReason.TargetNotRestrained,
            HoldDenyReason.TargetNotKnockedOut,
            HoldDenyReason.TargetAlreadyRestrained,
            HoldDenyReason.TargetKnockoutTooShort,
            HoldDenyReason.NoPlacementSite,
            HoldDenyReason.InvalidTrapSurface,
            HoldDenyReason.NoSpaceBelowTrap,
            HoldDenyReason.TrapZoneBlocked,
            HoldDenyReason.TrapTooClose,
            HoldDenyReason.PlayerTooClose,
            HoldDenyReason.TrapDetectionObstructed,
            HoldDenyReason.TrapOverhangsSurface,
            HoldDenyReason.TrapWouldUndermineWall,
            HoldDenyReason.TrapLimitReached,
            HoldDenyReason.SafeAlreadyOpened,
        };

        [Test]
        public void EligibilityReasons_MapToEligibilityLost(
            [ValueSource(nameof(EligibilityReasons))] HoldDenyReason reason)
        {
            Assert.AreEqual(HoldCancelReason.EligibilityLost, Map(reason));
        }

        [Test]
        public void TargetSideReasons_MapToTargetInvalid(
            [ValueSource(nameof(TargetSideReasons))] HoldDenyReason reason)
        {
            Assert.AreEqual(HoldCancelReason.TargetInvalid, Map(reason));
        }

        // 사유를 추가하고 변환에 배정하지 않으면 default로 흘러 TargetInvalid가 된다 —
        // 배우 자격 상실 사유라면 "재시도 가능" 안내가 "대상이 유효하지 않음"으로 뒤집힌다.
        // 조용히 새지 않도록, 새 사유가 위 두 목록 중 하나에 들어갔는지 여기서 강제한다.
        [Test]
        public void EveryDenyReason_IsClassified()
        {
            foreach (HoldDenyReason reason in System.Enum.GetValues(typeof(HoldDenyReason)))
            {
                // None은 거부가 아니므로(허용 신호) 변환 대상이 아니다.
                if (reason == HoldDenyReason.None)
                {
                    continue;
                }
                // 아래 넷은 위 목록이 아니라 각자의 전용 테스트가 고정한다.
                if (reason == HoldDenyReason.TooFar
                    || reason == HoldDenyReason.ActorIncapacitated
                    || reason == HoldDenyReason.EscapeNotOpen
                    || reason == HoldDenyReason.EscapeClosed)
                {
                    continue;
                }
                // 시작 전용 사유 — 취소로 올라오지 않는다. 역할은 홀드 도중 바뀌지 않고,
                // 시야는 어느 기믹에서도 지속 조건이 아니다(진행 중 취소 사유 목록에 없다).
                // 선점 실패(TargetBusy)도 시작 시점에만 난다 — 잡은 뒤에는 내가 예약자다. 진행 중 재요청
                // (AlreadyInProgress)도 시작 시점의 거부다 — 진행 중인 홀드는 그대로 돈다.
                if (reason == HoldDenyReason.WrongRole
                    || reason == HoldDenyReason.NoLineOfSight
                    || reason == HoldDenyReason.TargetBusy
                    || reason == HoldDenyReason.AlreadyInProgress)
                {
                    continue;
                }

                bool classified = System.Array.IndexOf(EligibilityReasons, reason) >= 0
                    || System.Array.IndexOf(TargetSideReasons, reason) >= 0;
                Assert.IsTrue(classified, $"거부 사유 {reason}가 취소 사유 변환에 배정되지 않았다.");
            }
        }
    }
}
