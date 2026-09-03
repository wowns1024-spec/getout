using System;
using System.Collections.Generic;
using System.Linq;
using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 로비 장비 카탈로그(Network)는 함정·무기 식별자를 문자열로 따로 든다. Interaction의
    // TrapKind·EquipmentKind가 바뀌어도 그쪽 테스트는 모른다(티켓-172 때 실제로 놓쳤다).
    // Network 쪽에 Interaction 참조를 넣으면 Interaction이 깨질 때 Network 테스트가 같이
    // 멈추므로, 결합은 enum을 소유한 이쪽에 둔다 — 여기가 깨지면 카탈로그에 한 줄 더하라고
    // 알리면 된다.
    public class LobbyLoadoutCatalogConsistencyTests
    {
        private static readonly HashSet<string> TrapKindNames = new HashSet<string>(
            Enum.GetNames(typeof(TrapKind)).Where(n => n != nameof(TrapKind.None)));

        private static readonly HashSet<string> EquipmentKindNames = new HashSet<string>(
            Enum.GetNames(typeof(EquipmentKind)));

        private static LobbyLoadoutCatalog Catalog() => new LobbyLoadoutCatalog();

        [Test]
        public void EveryTrapKind_IsListedInLobbyCatalog()
        {
            var listed = Catalog().Traps.Select(t => t.TrapId).ToList();
            var missing = TrapKindNames.Where(n => !listed.Contains(n)).ToList();
            Assert.IsEmpty(missing, $"로비 카탈로그에 없는 함정 종류: {string.Join(", ", missing)} — LobbyLoadoutCatalog에 추가 필요");
        }

        [Test]
        public void EveryLobbyTrapId_IsAKnownTrapKind()
        {
            var unknown = Catalog().Traps.Select(t => t.TrapId).Where(id => !TrapKindNames.Contains(id)).ToList();
            Assert.IsEmpty(unknown, $"TrapKind에 없는 로비 함정 식별자: {string.Join(", ", unknown)}");
        }

        [Test]
        public void EveryLobbyWeaponId_IsAKnownEquipmentKind()
        {
            var unknown = Catalog().Weapons.Select(w => w.WeaponId).Where(id => !EquipmentKindNames.Contains(id)).ToList();
            Assert.IsEmpty(unknown, $"EquipmentKind에 없는 로비 무기 식별자: {string.Join(", ", unknown)}");
        }

        // 계약 12.6 "로비 함정 최대 수량은 인게임 지급 수량과 같다". 인게임 지급은 준비 시간에
        // 전 종류 각 4개(사용자 확정 2026-09-03). 스포너가 기본값을 상수로 드러내므로 그것을
        // 직접 읽는다 — 프리팹 인스펙터로 덮어쓴 값까지는 못 보지만, 수량 조정은 상수로 하기로 했다.
        private const int PreparationGrantPerKind = GetOut.Interaction.Network.NetworkMatchSpawner.DefaultInitialTrapCountPerKind;

        [Test]
        public void LobbyTrapCount_MatchesPreparationGrant()
        {
            foreach (TrapSlotState slot in Catalog().Traps)
            {
                Assert.AreEqual(PreparationGrantPerKind, slot.MaxCount, $"{slot.TrapId} 로비 최대 수량이 인게임 지급량과 다르다");
                Assert.AreEqual(slot.MaxCount, slot.RemainingCount, $"{slot.TrapId} 로비 초기 잔량은 최대와 같아야 한다");
            }
        }
    }
}
