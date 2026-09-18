using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>대기방 연습장</b> — 로비(축구장)에 들어온 사람에게 <b>고른 역할의</b> 기본 무기를 쥐여 주고,
    // 그 역할을 상호작용 규칙에도 알려 준다.
    //
    // 본게임은 NetworkMatchSpawner 가 준비 시작 시각에 한 번 명부를 세우고 지급한다. 로비에는 그
    // 스포너가 없고(경기 진행물이라 로비에 두면 축구장 한가운데 금고가 선다) 최종 역할도 아직 없다.
    // 대신 <b>로비에서 고른 희망 역할</b>(LobbyPlayerInfo.PreferredRole)이 이미 복제되고 있으므로
    // 그것을 연습용 역할로 쓴다.
    //
    // <b>역할을 바꾸면 무기도 바뀐다</b>(사용자 요청 2026-09-18). 집주인은 마취총, 도둑은 테이저다.
    // 그리고 이 컴포넌트가 장부의 역할 공급자이므로, <b>도둑을 고르면 함정 설치가 WrongRole 로 막힌다</b> —
    // 설치 규칙을 따로 손대지 않아도 G 키가 안 먹는다.
    //
    // <b>탄약은 줄지 않는다.</b> 로비 장부의 경기 시계가 음수라(스텁 -1) WeaponUseRule 이 「준비 시간」
    // 갈래를 탄다 — 탄약을 소모하지 않고 쿨다운만 찍으며 맞아도 피해가 없다. 검증된 길을 그대로 쓰는
    // 것이 요점이고 규칙 층은 한 줄도 고치지 않았다. 본게임은 제 시계를 쓰므로 마취총 6발·테이저 3발이
    // 그대로 산다.
    //
    // <b>로비 장부는 본게임과 별개다.</b> 로비 씬이 내려가면 장부도 같이 사라지므로 여기서 쓴 탄약·역할이
    // 본게임으로 새지 않는다.
    public sealed class LobbyPracticeIssuer : NetworkBehaviour, IActorRoleSource
    {
        // 로비 목록을 아직 못 읽었을 때 줄 무기 — 다섯 중 넷이 도둑이라 테이저다.
        [SerializeField] private EquipmentKind _fallbackWeapon = EquipmentKind.TaserGun;

        private InteractionLedgerContext _context;

        // actorId → 연습용 역할. IActorRoleSource 로 장부가 읽는다.
        private readonly Dictionary<int, PlayerRole> _roles = new Dictionary<int, PlayerRole>();
        // actorId → 지금 쥐여 준 기본 무기. 역할이 바뀌면 이 값과 달라져 교체가 일어난다.
        private readonly Dictionary<int, EquipmentKind> _issued = new Dictionary<int, EquipmentKind>();

        public override void Spawned()
        {
            _roles.Clear();
            _issued.Clear();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 장부가 우리를 계속 붙들고 있지 않게 떼어 둔다 — 로비가 끝나면 이 역할은 의미가 없다.
            if (_context != null && ReferenceEquals(_context.RoleSource, this))
            {
                _context.RoleSource = null;
            }
            _roles.Clear();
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
            // 역할 공급자 자리를 우리가 맡는다. 최종 역할은 아직 없고(로비) 희망 역할이 진실이다.
            if (!ReferenceEquals(_context.RoleSource, this))
            {
                _context.RoleSource = this;
            }

            ILobbyService lobby = NetworkServices.Instance != null ? NetworkServices.Instance.Lobby : null;
            if (lobby == null)
            {
                return;   // 로비 서비스가 아직 없다 — 목록 없이 역할을 정하지 않는다
            }

            IReadOnlyList<LobbyPlayerInfo> players = lobby.Players;
            for (int i = 0; i < players.Count; i++)
            {
                LobbyPlayerInfo info = players[i];
                // PlayerId 와 actorId 는 둘 다 PlayerRef.RawEncoded 라 그대로 같다
                // (FusionLobbyBackend.ToPlayerId/ToPlayerRef 참고).
                int actorId = info.Id.Value;
                PlayerRole role = info.PreferredRole == RolePreference.Homeowner
                    ? PlayerRole.Homeowner
                    : PlayerRole.Thief;
                _roles[actorId] = role;

                EquipmentKind want = role == PlayerRole.Homeowner
                    ? EquipmentKind.TranquilizerGun
                    : EquipmentKind.TaserGun;
                EnsureWeapon(actorId, want);
                EnsureBat(actorId, role);
            }
        }

        // 원하는 기본 무기를 쥐여 준다. 이미 다른 것을 들고 있으면 바꿔 준다.
        //
        // GrantBasicWeapon 은 <b>중복 지급에 예외를 던진다</b>("기본 무기는 한 번만 지급한다") —
        // 경기용 계약이라 그대로 두고, 여기서는 먼저 비운 뒤 다시 준다. 로비에서는 떨어뜨릴 것이
        // 없으므로 바닥에 흘리지 않는다(dropToGround: false) — 축구장에 총이 쌓이면 안 된다.
        private void EnsureWeapon(int actorId, EquipmentKind want)
        {
            if (_issued.TryGetValue(actorId, out EquipmentKind have) && have == want
                && _context.Equipment.TryGetBasicWeapon(actorId, out _))
            {
                return;
            }
            if (_context.Equipment.TryGetBasicWeapon(actorId, out EquipmentItem current))
            {
                if (current.Kind == want)
                {
                    _issued[actorId] = want;
                    return;
                }
                _context.Equipment.RemoveActor(actorId, dropToGround: false);
            }
            _context.Equipment.GrantBasicWeapon(actorId, want);
            _issued[actorId] = want;
        }

        // <b>2번 칸은 언제나 방망이다</b>(사용자 요청 2026-09-18). 1번이 기본 무기(총), 2번이 자유 칸이다.
        //
        // 로비에서는 함정을 깔지 않기로 했으므로(축구장 바닥에 분류가 없고, 붕괴는 타일·낙차까지 필요하다)
        // 자유 칸을 근접 무기로 채운다. 들어오자마자 총과 방망이를 둘 다 만져 볼 수 있게 된다.
        //
        // 역할을 바꾸면 EnsureWeapon 이 RemoveActor 로 칸을 비우므로 방망이도 같이 사라진다 — 그래서
        // 무기 다음에 부르고, 이미 들고 있으면 아무 일도 하지 않는다.
        private void EnsureBat(int actorId, PlayerRole role)
        {
            if (_context.Equipment.Carries(actorId, EquipmentKind.BaseballBat))
            {
                return;
            }
            if (!_context.Equipment.HasFreeGeneralSlot(actorId))
            {
                return;   // 칸이 찼다 — 손에 든 것을 뺏지 않는다
            }
            EquipmentItem bat = _context.Equipment.CreateGroundItem(EquipmentKind.BaseballBat);
            // 획득 경로를 그대로 탄다 — 칸 계산·교환 규칙이 한 곳에만 있게. 로비에는 떨어뜨릴 자리를
            // 따질 것이 없으므로 유효 표면은 참으로 넘긴다(교환이 일어나지 않는 빈 칸 획득이다).
            ActorSnapshot actor = new ActorSnapshot(
                actorId, role, 0f, true, IncapacitationKind.None,
                _context.MatchElapsedSeconds, _context.Equipment.GetEquipmentFlags(actorId));
            _context.Equipment.TryPickUp(in actor, bat.ItemId, hasValidDropSurface: true);
        }

        /// <summary>연습용 역할 — 로비에서 고른 희망 역할이다. 설치 규칙(집주인만)이 이 값을 읽는다.</summary>
        public bool TryGetRole(int actorId, out PlayerRole role) => _roles.TryGetValue(actorId, out role);
    }
}
