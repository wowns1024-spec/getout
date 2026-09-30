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

        // ★ 로비는 함정을 싣지 않는다(S15P21E101-485, 2026-09-21). 목록이 비어 있어
        //   이 규칙은 지금 공허하게 참이다. 그래도 지우지 않고 남긴다 —
        //   함정이 돌아오면 이 테스트가 그때부터 다시 일한다.
        [Test]
        public void 함정_번호는_0부터_빈틈없이_오름차순이다()
        {
            AssertSlotIndexRules(_catalog.Traps.Select(t => t.SlotIndex).ToList(), "함정", allowEmpty: true);
        }

        /// <summary>
        /// 위 규칙은 비어 있어도 통과한다. <b>「비어 있다」 자체는 이 테스트가 지킨다</b> —
        /// 둘을 갈라 두지 않으면 목록이 조용히 되살아나도 아무도 모른다.
        /// </summary>
        [Test]
        public void 로비는_함정을_싣지_않는다()
        {
            Assert.That(_catalog.Traps, Is.Empty,
                "함정이 생겼다 — 계약 12.6(로비 최대 수량 = 인게임 지급 수량)과 같이 움직였는지 보고, "
                + "이 파일의 '함정이 없는 동안'이라고 적힌 세 자리를 되살릴 차례다.");
        }

        // "Weapons와 Traps는 각각 독립적으로 번호를 부여한다.
        //  무기 0번과 함정 0번이 동시에 존재한다."
        //
        // ★ 함정이 없는 동안은 「동시에 존재한다」를 확인할 수 없다(S15P21E101-485).
        //   무기 쪽만 남기고, 함정이 비어 있다는 것을 같이 못박아 둔다 —
        //   그래야 함정이 돌아왔을 때 이 테스트가 먼저 멈추고 되살릴 자리를 알려 준다.
        [Test]
        public void 두_목록은_번호를_독립적으로_매긴다()
        {
            Assert.That(_catalog.Weapons.Any(w => w.SlotIndex == 0), Is.True, "무기 0번이 없다");
            Assert.That(_catalog.Traps, Is.Empty,
                "함정이 생겼다 — 함정 0번이 무기 0번과 따로 매겨지는지 여기서 다시 확인할 차례다.");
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
        // 실제 사격·설치가 아직 없다. 참으로 두면 UI 가 눌리는 버튼을 만든다.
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

        // 이 목록은 Interaction 의 EquipmentKind · TrapKind 이름을 옮겨 적은 것이다.
        //
        // ★ 이 테스트는 저쪽과 대조하지 않는다. GetOut.Network.Tests 는 GetOut.Network
        //   만 참조하므로 enum 을 볼 수 없다. 참조를 넣으면 Interaction 이 깨질 때 내
        //   브랜치의 테스트가 함께 멈춘다 — 그 결합을 만들지 않는다.
        //
        //   그래서 이것이 잡는 것은 "내가 이 목록을 말없이 바꿨는가" 뿐이다.
        //
        // ⚠️ 저쪽이 이름을 바꾸는 경우는 여기서 못 잡는다. 그 사각지대가 실제로
        //    드러났다 (2026-09-03) — 티켓 172 로 TrapKind 에 Banana · Slime 이 늘어난 것을
        //    이 테스트는 못 봤고 11개가 전부 통과했다. 알려준 것은 MR !130 리뷰였다.
        //    사람 확인은 "가끔 놓친다" 가 아니라 "리뷰가 없으면 못 잡는다" 다.
        //
        // ★ 그 대조는 Interaction 쪽 테스트가 맡는다 (J3 합의 2026-09-03).
        //   GetOut.Interaction.Tests 가 GetOut.Network 를 참조해 "카탈로그 함정 식별자 =
        //   TrapKind 에서 None 을 뺀 전부" 를 고정한다. 방향이 반대인 것이 요점이다 — enum 을 고치는
        //   사람의 테스트가 깨져야 그 사람이 안다. 베끼는 쪽에 두면 원본을 바꾼 사람은
        //   아무 신호도 못 받고, 정작 사본 쪽 브랜치만 멈춘다.
        [Test]
        public void 식별자가_약속한_문자열에서_바뀌지_않았다()
        {
            Assert.That(_catalog.Weapons.Select(w => w.WeaponId),
                Is.EquivalentTo(new[] { "TranquilizerGun", "TaserGun" }));

            // ★ 함정이 없는 동안이라 기대값도 비어 있다(S15P21E101-485).
            //   예전에는 일곱 종류를 적어 두고 「이 줄이 깨졌다면 함정 종류가 늘어난 것」으로 썼다.
            //   목록이 비면서 그 역할은 위 주석이 말한 Interaction 쪽 테스트만 남았다 —
            //   그쪽은 enum 을 소유한 편에 있어 계속 산다.
            Assert.That(_catalog.Traps.Select(t => t.TrapId), Is.Empty);
        }

        /// <param name="allowEmpty">
        /// 빈 목록을 통과시킬 것인가. <b>기본은 거짓이다</b> — 목록이 조용히 비는 것은
        /// 대개 결함이라 기본값이 그것을 잡아야 한다. 참으로 주는 자리는
        /// <b>「비었다」를 따로 못박아 둔 곳</b>뿐이다.
        /// </param>
        private static void AssertSlotIndexRules(IReadOnlyList<int> indices, string 이름, bool allowEmpty = false)
        {
            if (allowEmpty == false)
            {
                Assert.That(indices, Is.Not.Empty, $"{이름} 목록이 비었다");
            }
            Assert.That(indices.Distinct().Count(), Is.EqualTo(indices.Count), $"{이름} 번호 중복");
            Assert.That(indices, Is.Ordered, $"{이름} 번호가 오름차순이 아니다");

            for (int i = 0; i < indices.Count; i++)
            {
                Assert.That(indices[i], Is.EqualTo(i), $"{이름} {i}번 자리에 {indices[i]}번이 있다");
            }
        }
    }
}
