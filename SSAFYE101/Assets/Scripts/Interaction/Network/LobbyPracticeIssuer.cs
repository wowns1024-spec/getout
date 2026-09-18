using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>대기방 연습장 지급</b> — 로비(축구장)에 들어온 사람에게 기본 무기를 쥐여 준다.
    //
    // 본게임은 NetworkMatchSpawner 가 <b>준비 시작 시각에 단 한 번</b> 명부를 세우고 지급한다. 로비에는
    // 그 스포너가 없고(경기 진행물이라 로비에 두면 축구장 한가운데 금고가 선다) 역할도 아직 안 정해졌다.
    // 그래서 여기서 따로, 들어온 순서대로 준다.
    //
    // <b>탄약은 줄지 않는다.</b> 로비 장부의 경기 시계가 음수라(InteractionLedgerContext 의 스텁 -1)
    // WeaponUseRule 이 「준비 시간」 갈래를 탄다 — 탄약을 소모하지 않고 쿨다운만 찍으며, 맞아도 피해가
    // 없다. 새 규칙을 만들지 않고 이미 검증된 길을 그대로 쓰는 것이 요점이다. 본게임은 제 시계를 쓰므로
    // 마취총 6발·테이저 3발이 그대로 산다(사용자 결정 2026-09-18).
    //
    // <b>로비 장부는 본게임과 별개다.</b> 이 컴포넌트가 붙은 장부는 로비 씬의 것이고, 씬이 내려가면 같이
    // 사라진다. 로비에서 쏜 탄약·깐 함정이 본게임으로 새지 않는 것은 그 덕이다.
    public sealed class LobbyPracticeIssuer : NetworkBehaviour
    {
        // 역할이 아직 없는 자리다 — 무엇을 줄지는 여기서 정한다. 도둑이 다섯 중 넷이라 테이저를 기본으로
        // 두고, 역할이 이미 정해진 사람(되돌아온 경우)은 그 역할의 무기를 준다.
        [SerializeField] private EquipmentKind _defaultWeapon = EquipmentKind.TaserGun;

        private InteractionLedgerContext _context;
        private readonly HashSet<int> _issued = new HashSet<int>();

        public override void Spawned()
        {
            _issued.Clear();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;   // 장비 장부는 Host 것이다
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
                if (_context == null)
                {
                    return;   // 아직 안 섰다 — 다음 틱에 다시 본다
                }
            }

            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                int actorId = ActorIds.From(player);
                if (_issued.Contains(actorId))
                {
                    continue;
                }
                // 이미 들고 있으면(재입장·중복 호출) 다시 주지 않는다 — 코어가 던진다.
                if (_context.Equipment.TryGetBasicWeapon(actorId, out _))
                {
                    _issued.Add(actorId);
                    continue;
                }
                _context.Equipment.GrantBasicWeapon(actorId, WeaponFor(actorId));
                _issued.Add(actorId);
            }
        }

        // 역할이 확정돼 있으면 그 역할의 기본 무기, 아니면 설정값.
        private EquipmentKind WeaponFor(int actorId)
        {
            if (_context.TryGetRole(actorId, out PlayerRole role))
            {
                return role == PlayerRole.Homeowner ? EquipmentKind.TranquilizerGun : EquipmentKind.TaserGun;
            }
            return _defaultWeapon;
        }
    }
}
