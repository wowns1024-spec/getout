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

        // <b>연습용 근접 무기를 바닥에 깐다</b>(사용자 요청 2026-09-21). 총 개수이고 종류는
        // 방망이·프라이팬을 번갈아 채운다 — 둘 다 공용 근접 무기라 역할을 가리지 않는다.
        [SerializeField, Min(0)] private int _practiceMeleeCount = 5;

        // 스폰 지점에서 얼마나 앞에 놓을지(m). 자리 위에 그대로 놓으면 아바타가 아이템을 깔고 선다.
        [SerializeField, Min(0f)] private float _practiceMeleeOffsetMeters = 1.6f;

        private InteractionLedgerContext _context;
        private bool _practiceMeleePlaced;

        // actorId → 연습용 역할. IActorRoleSource 로 장부가 읽는다.
        private readonly Dictionary<int, PlayerRole> _roles = new Dictionary<int, PlayerRole>();
        // actorId → 지금 쥐여 준 기본 무기. 역할이 바뀌면 이 값과 달라져 교체가 일어난다.
        private readonly Dictionary<int, EquipmentKind> _issued = new Dictionary<int, EquipmentKind>();

        public override void Spawned()
        {
            _roles.Clear();
            _issued.Clear();
            _practiceMeleePlaced = false;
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
            _practiceMeleePlaced = false;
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
            PlacePracticeMelee();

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
            }
        }

        // 원하는 기본 무기를 쥐여 준다. 이미 다른 것을 들고 있으면 바꿔 준다.
        //
        // GrantBasicWeapon 은 <b>중복 지급에 예외를 던진다</b>("기본 무기는 한 번만 지급한다") —
        // 경기용 계약이라 그대로 두고, 여기서는 먼저 거둔 뒤 다시 준다. 바닥에 흘리지 않는다 —
        // 축구장에 총이 쌓이면 안 된다.
        //
        // <b>거두는 것은 지급품뿐이다.</b> 가방을 통째로 비우면 연습하려고 주워 든 근접 무기까지
        // 같이 사라진다(사용자 신고 2026-09-21).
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
                _context.Equipment.RemoveBasicWeapon(actorId);
            }
            _context.Equipment.GrantBasicWeapon(actorId, want);
            _issued[actorId] = want;
        }

        // <b>근접 무기는 손에 쥐여 주지 않고 바닥에 깐다</b>(사용자 요청 2026-09-21).
        //
        // 09-18 에는 2번 자유 칸에 방망이를 강제로 넣었는데, 그러면 <b>줍고 떨구는 것을 연습할 수
        // 없다</b> — 이미 들고 있으니 주울 것이 없고, 버리면 다시 들어온다(들고 있지 않으면 매 틱
        // 다시 쥐여 주는 구조였다). 바닥에 깔아 두면 줍기·떨구기·칸 교환이 전부 본게임과 같은 경로로
        // 돈다. 1번 기본 무기(총)를 역할에 맞춰 주는 것은 그대로다.
        //
        // <b>자리는 스폰 지점에서 가져온다.</b> 축구장에는 지상 장비 표식(InteractionSpawnPoint)이
        // 없고, 있어야 할 이유도 없다 — 경기 배치물이 아니라 연습용이다. 대신 사람이 내려서는 자리
        // (PlayerSpawnPoint)가 이미 다섯 군데 서 있으므로 그 앞에 하나씩 놓는다. 들어오자마자 눈앞에
        // 보이고, 씬에 무엇을 더 놓을 필요가 없다.
        //
        // 지점보다 개수가 많으면 앞에서부터 다시 쓰되 놓는 방향을 돌려 서로 겹치지 않게 한다.
        private void PlacePracticeMelee()
        {
            if (_practiceMeleePlaced || _practiceMeleeCount <= 0)
            {
                return;
            }
            if (_context.EquipmentManager == null)
            {
                return;   // 장비 매니저가 아직 안 섰다 — 다음 틱에 다시 본다
            }
            PlayerSpawnPoint[] spots = FindSpawnSpots();
            if (spots.Length == 0)
            {
                // 표식이 하나도 없으면 이 오브젝트 둘레에 흩어 놓는다. 연습용이라 자리가 정확할
                // 필요는 없고, 조용히 아무것도 안 놓는 것보다 눈에 보이는 편이 낫다.
                Debug.LogWarning("[LobbyPracticeIssuer] 스폰 지점이 없다 — 연습용 근접 무기를 원점 둘레에 놓는다", this);
            }
            for (int i = 0; i < _practiceMeleeCount; i++)
            {
                // 방망이·프라이팬을 번갈아. 홀수면 방망이가 하나 더 간다.
                EquipmentKind kind = (i % 2) == 0 ? EquipmentKind.BaseballBat : EquipmentKind.FryingPan;
                _context.EquipmentManager.HostCreateGroundItem(kind, MeleeSpot(spots, i));
            }
            _practiceMeleePlaced = true;
        }

        private PlayerSpawnPoint[] FindSpawnSpots()
        {
            PlayerSpawnPoint[] all = FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None);
            int mine = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.scene == gameObject.scene)
                {
                    mine++;
                }
            }
            var spots = new PlayerSpawnPoint[mine];
            int at = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.scene == gameObject.scene)
                {
                    spots[at++] = all[i];   // 다른 씬(본게임)의 지점이 섞이지 않게 거른다
                }
            }
            return spots;
        }

        // 바닥을 찾아 내려 쏘는 사거리(m). 스폰 지점이 바닥에서 뜬 높이(피벗 1m)보다 넉넉하다.
        private const float SpotProbeRange = 4f;

        // i 번째 무기를 놓을 자리. 지점 앞쪽 _practiceMeleeOffsetMeters 이고, 같은 지점을 두 번 쓰면
        // 한 바퀴 돌려 겹치지 않게 한다. 높이는 그 자리의 <b>실제 바닥</b>이다(아래 주석).
        private Vector3 MeleeSpot(PlayerSpawnPoint[] spots, int i)
        {
            Vector3 origin = transform.position;
            Vector3 forward = Vector3.forward;
            if (spots.Length > 0)
            {
                Transform spot = spots[i % spots.Length].transform;
                origin = spot.position;
                forward = spot.forward;
            }
            int lap = spots.Length > 0 ? i / spots.Length : i;
            Quaternion turn = Quaternion.Euler(0f, lap * 90f, 0f);
            Vector3 flat = new Vector3(forward.x, 0f, forward.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = Vector3.forward;   // 지점이 위를 보고 있으면 방향을 못 읽는다
            }
            Vector3 spotPoint = origin + turn * flat.normalized * _practiceMeleeOffsetMeters;
            // <b>바닥은 재서 찾는다.</b> 스폰 지점은 아바타 피벗(캡슐 가운데) 자리라 바닥보다 높이 떠
            // 있는데, 그 높이를 상수로 베껴 오면 <b>두 벌</b>이 된다 — 캡슐이 바뀌면 한쪽만 고쳐지고
            // 아이템이 공중에 뜬다(PlayerSpawnPoint 가 그 상수를 한 자리에만 두는 이유와 같다).
            // 아래로 쏘면 지점이 조금 어긋나 있어도 실제 바닥에 놓인다.
            if (Runner != null && Runner.GetPhysicsScene().Raycast(
                    spotPoint + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor,
                    SpotProbeRange, ~0, QueryTriggerInteraction.Ignore))
            {
                return floor.point;
            }
            return spotPoint;
        }

        /// <summary>연습용 역할 — 로비에서 고른 희망 역할이다. 설치 규칙(집주인만)이 이 값을 읽는다.</summary>
        public bool TryGetRole(int actorId, out PlayerRole role) => _roles.TryGetValue(actorId, out role);
    }
}
