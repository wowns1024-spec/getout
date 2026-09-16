using System;
using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 변환표가 어휘와 어긋나지 않는지 고정한다. 종류가 늘면 두 곳(우리 enum·Core의 HeldItemKind)을
    // 같이 고쳐야 하는데, 한쪽만 고치면 새 장비가 조용히 맨손으로 보인다 — 예외도 로그도 없이.
    public sealed class HeldItemMappingTests
    {
        [Test]
        public void 모든_장비_종류에_대응하는_표시값이_있다()
        {
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
            {
                Assert.That(HeldItemMapping.FromEquipment(kind), Is.Not.EqualTo(HeldItemKind.None),
                    $"{kind}에 표시값이 없다 — HeldItemKind와 변환표에 추가할 것");
            }
        }

        [Test]
        public void 모든_함정_종류에_대응하는_표시값이_있다()
        {
            foreach (TrapKind kind in Enum.GetValues(typeof(TrapKind)))
            {
                if (kind == TrapKind.None) { continue; } // 손에 함정이 없다는 뜻이라 맨손이 맞다
                Assert.That(HeldItemMapping.FromTrap(kind), Is.Not.EqualTo(HeldItemKind.None),
                    $"{kind}에 표시값이 없다 — HeldItemKind와 변환표에 추가할 것");
            }
        }

        [Test]
        public void 서로_다른_장비는_서로_다른_표시값을_갖는다()
        {
            var seen = new System.Collections.Generic.HashSet<HeldItemKind>();
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
            {
                Assert.That(seen.Add(HeldItemMapping.FromEquipment(kind)), Is.True,
                    $"{kind}의 표시값이 다른 장비와 겹친다 — 손 모델이 뒤바뀐다");
            }
            foreach (TrapKind kind in Enum.GetValues(typeof(TrapKind)))
            {
                if (kind == TrapKind.None) { continue; }
                Assert.That(seen.Add(HeldItemMapping.FromTrap(kind)), Is.True,
                    $"{kind}의 표시값이 다른 것과 겹친다");
            }
        }

        // 공격 승인 신호가 싣는 AttackWeapon(표시 어휘)에서 그 무기의 재사용 대기를 되찾으려면 역이 성립해야 한다.
        // 한쪽만 고치면 모션 속도가 조용히 엉뚱한 무기 값으로 돈다 — 예외도 로그도 없이.
        [Test]
        public void 장비의_표시값은_같은_장비로_되돌아온다()
        {
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
            {
                HeldItemKind shown = HeldItemMapping.FromEquipment(kind);
                Assert.That(HeldItemMapping.TryToEquipment(shown, out EquipmentKind back), Is.True,
                    $"{shown}에서 장비를 못 되찾는다 — TryToEquipment에 추가할 것");
                Assert.That(back, Is.EqualTo(kind), $"{kind} → {shown} → {back} 으로 어긋난다");
            }
        }

        [Test]
        public void 맨손과_함정_표시값은_장비가_아니다()
        {
            Assert.That(HeldItemMapping.TryToEquipment(HeldItemKind.None, out _), Is.False);
            foreach (TrapKind kind in Enum.GetValues(typeof(TrapKind)))
            {
                if (kind == TrapKind.None) { continue; }
                HeldItemKind shown = HeldItemMapping.FromTrap(kind);
                Assert.That(HeldItemMapping.TryToEquipment(shown, out _), Is.False,
                    $"{shown}(함정)이 장비로 되돌아온다 — 무기 설정 조회가 엉뚱한 값을 준다");
            }
        }

        [Test]
        public void 손에_함정이_없으면_맨손이다()
        {
            Assert.That(HeldItemMapping.FromTrap(TrapKind.None), Is.EqualTo(HeldItemKind.None));
        }
    }
}
