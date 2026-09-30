using System.Collections.Generic;
using System.Linq;
using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 계약(<c>ILobbyLoadoutService</c>)이 글로 적어둔 규칙을 표로 옮긴 것이다.
    ///
    /// <para>
    /// <b>주석은 지켜지는지 확인되지 않는다.</b> SlotIndex 다섯 규칙과 v1 반환값은
    /// 목록을 한 줄 고치는 것만으로 깨질 수 있어서, 깨지는 순간을 여기서 잡는다.
    /// </para>
    /// </summary>
    public sealed class LobbyLoadoutCatalogTests
    {
        private LobbyLoadoutCatalog _catalog;

        [SetUp]
        public void SetUp() => _catalog = new LobbyLoadoutCatalog();

        // ── SlotIndex 규칙 ─────────────────────────────────────────────

        [Test]
        public void 무기_번호는_0부터_빈틈없이_오름차순이다()
        {
            AssertSlotIndexRules(_catalog.Weapons.Select(w => w.SlotIndex).ToList(), "무기");
        }

        [Test]
        public void 로비에는_함정_슬롯이_없다()
        {
            Assert.That(_catalog.Traps, Is.Empty, "로비는 함정을 지급하지 않는다");
        }

        // 비어 있는 함정 목록이 무기 슬롯 번호에 영향을 주지 않아야 한다.
        [Test]
        public void 함정이_없어도_무기는_0번부터_시작한다()
        {
            Assert.That(_catalog.Weapons.Any(w => w.SlotIndex == 0), Is.True, "무기 0번이 없다");
            Assert.That(_catalog.Traps, Is.Empty);
        }

        // "로비 세션 동안 같은 장비는 같은 SlotIndex를 유지한다."
        // 두 번 읽어도 같은 배치라는 것으로 확인한다.
        [Test]
        public void 다시_읽어도_같은_번호에_같은_장비가_있다()
        {
            var first = _catalog.Weapons.Select(w => (w.SlotIndex, w.WeaponId)).ToList();
            var second = _catalog.Weapons.Select(w => (w.SlotIndex, w.WeaponId)).ToList();

            Assert.That(second, Is.EqualTo(first));
        }

        // ── v1 반환값 ──────────────────────────────────────────────────

        // "CurrentAmmo == MaxAmmo (차감 없음)"
        [Test]
        public void v1_무기는_탄약이_가득_차_있다()
        {
            foreach (WeaponSlotState weapon in _catalog.Weapons)
            {
                Assert.That(weapon.CurrentAmmo, Is.EqualTo(weapon.MaxAmmo), $"{weapon.WeaponId} 탄약");
            }
        }

        // "RemainingCount == MaxCount (차감 없음)"
        [Test]
        public void v1_함정은_수량이_가득_차_있다()
        {
            foreach (TrapSlotState trap in _catalog.Traps)
            {
                Assert.That(trap.RemainingCount, Is.EqualTo(trap.MaxCount), $"{trap.TrapId} 수량");
            }
        }

        // "CanUse == false, CanPlace == false"
        // 고정 카탈로그의 기본값이다. 실제 연습장 사격 권한은 별도 런타임 공급자가 제공한다.
        [Test]
        public void v1_은_아직_쓸_수_없다()
        {
            Assert.That(_catalog.Weapons.Any(w => w.CanUse), Is.False, "쓸 수 있는 무기가 있다");
            Assert.That(_catalog.Traps.Any(t => t.CanPlace), Is.False, "놓을 수 있는 함정이 있다");
        }

        // 수량이 0이면 UI 가 "다 썼다"로 읽는다. v1 은 안 쓴 상태여야 한다.
        [Test]
        public void v1_수량은_0이_아니다()
        {
            foreach (WeaponSlotState weapon in _catalog.Weapons)
            {
                Assert.That(weapon.MaxAmmo, Is.GreaterThan(0), $"{weapon.WeaponId} 최대 탄약");
            }
            foreach (TrapSlotState trap in _catalog.Traps)
            {
                Assert.That(trap.MaxCount, Is.GreaterThan(0), $"{trap.TrapId} 최대 수량");
            }
        }

        // ── 식별자 ────────────────────────────────────────────────────

        // UI 가 이 값으로 아이콘과 이름을 찾는다. 비어 있으면 조회가 실패한다.
        [Test]
        public void 식별자가_비어_있지_않다()
        {
            foreach (WeaponSlotState weapon in _catalog.Weapons)
            {
                Assert.That(string.IsNullOrWhiteSpace(weapon.WeaponId), Is.False, $"{weapon.SlotIndex}번 무기");
            }
            foreach (TrapSlotState trap in _catalog.Traps)
            {
                Assert.That(string.IsNullOrWhiteSpace(trap.TrapId), Is.False, $"{trap.SlotIndex}번 함정");
            }
        }

        // 같은 식별자가 두 슬롯에 있으면 UI 매핑이 갈린다.
        [Test]
        public void 같은_식별자가_두_번_나오지_않는다()
        {
            var weaponIds = _catalog.Weapons.Select(w => w.WeaponId).ToList();
            var trapIds = _catalog.Traps.Select(t => t.TrapId).ToList();

            Assert.That(weaponIds.Distinct().Count(), Is.EqualTo(weaponIds.Count), "무기 식별자 중복");
            Assert.That(trapIds.Distinct().Count(), Is.EqualTo(trapIds.Count), "함정 식별자 중복");
        }

        // 무기 식별자는 유지하고 로비 함정은 비어 있어야 한다.
        // Interaction의 LobbyLoadoutCatalogConsistencyTests도 같은 미지급 정책을 검증한다.
        [Test]
        public void 식별자가_약속한_문자열에서_바뀌지_않았다()
        {
            Assert.That(_catalog.Weapons.Select(w => w.WeaponId),
                Is.EquivalentTo(new[] { "TranquilizerGun", "TaserGun" }));

            Assert.That(_catalog.Traps, Is.Empty, "본게임 함정을 로비 카탈로그에 넣지 않는다");
        }

        private static void AssertSlotIndexRules(IReadOnlyList<int> indices, string 이름)
        {
            Assert.That(indices, Is.Not.Empty, $"{이름} 목록이 비었다");
            Assert.That(indices.Distinct().Count(), Is.EqualTo(indices.Count), $"{이름} 번호 중복");
            Assert.That(indices, Is.Ordered, $"{이름} 번호가 오름차순이 아니다");

            for (int i = 0; i < indices.Count; i++)
            {
                Assert.That(indices[i], Is.EqualTo(i), $"{이름} {i}번 자리에 {indices[i]}번이 있다");
            }
        }
    }
}
