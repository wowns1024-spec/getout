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

        [Test]
        public void 손에_함정이_없으면_맨손이다()
        {
            Assert.That(HeldItemMapping.FromTrap(TrapKind.None), Is.EqualTo(HeldItemKind.None));
        }
    }
}
