using System;
using Fusion;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 관전 대상 술어 설치 — Network의 관전 표면(RegisterSpectatorTargetCheck)에 우리 판정을 꽂고,
    // 복제 변경 감지가 낸 "집합이 달라졌다"를 NotifySpectatorTargetsChanged로 넘긴다.
    // MatchBridgeInstaller와 같은 자리(살림 묶음 프리팹)에 붙는다.
    //
    // 술어(Network가 못 박음, 2026-09-04): 도둑이고 개인 결과가 미확정이고 속박되지 않은 사람.
    // 집주인·확정자(탈출·체포·이탈)·속박자는 거짓. 수면·기절은 조건이 아니다(스스로 풀린다).
    // 명부에 없는 PlayerId는 Network 표면이 먼저 거짓으로 막으므로 여기서는 다루지 않는다.
    //
    // 위 셋 말고 조건이 하나 더 있다 — 아바타가 존재하는가(CanSpectate의 TryGetPlayerObject).
    // 결과·팀·접속·속박 조건을 대신하는 주 판정이 아니고, 실제로 관전 가능한 아바타가 존재하는지를
    // 확인하는 마지막 안전 조건이다(Network와 합의, 2026-09-07). 탈출자의 몸을 디스폰하면서 생긴
    // 구간이라 이 목록에 없으면 다음 사람이 중복 검사로 보고 지운다.
    //
    // 클라이언트에서도 불린다(UI가 각 피어에서 CanSpectate를 부른다) — 그래서 Host 장부가 아니라
    // 복제된 값(NetworkMatchAuthority의 개인 결과, 아바타의 NetworkRestraintAuthority.IsRestrained)만 읽는다.
    [DisallowMultipleComponent]
    public sealed class SpectatorTargetInstaller : MonoBehaviour
    {
        [SerializeField] private InteractionLedgerContext _context;

        private NetworkServices _services;
        private Func<PlayerId, bool> _check;

        private void Start()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            if (_context == null)
            {
                Debug.LogWarning("[SpectatorTargetInstaller] 장부 컨텍스트가 씬에 없다 — 관전 판정이 배선되지 않는다");
                return;
            }
            _services = NetworkServices.Instance;
            if (_services == null)
            {
                // 세션 없이 씬을 직접 연 단독 검증 — 관전 표면이 없으니 등록할 곳도 없다.
                return;
            }
            _check = CanSpectate;
            _services.RegisterSpectatorTargetCheck(_check);
            _context.SpectatorTargetsChanged += ForwardChanged;
        }

        private void OnDestroy()
        {
            // 씬이 내려가면 술어도 내린다 — NetworkServices는 씬을 넘어 살아서 안 풀면
            // 파괴된 컨텍스트를 읽는 술어가 남는다(Network가 예외를 거짓으로 막지만 로그가 남는다).
            if (_services != null)
            {
                _services.UnregisterSpectatorTargetCheck(_check);
            }
            if (_context != null)
            {
                _context.SpectatorTargetsChanged -= ForwardChanged;
            }
        }

        private void ForwardChanged()
        {
            if (_services != null)
            {
                _services.NotifySpectatorTargetsChanged();
            }
        }

        private bool CanSpectate(PlayerId id)
        {
            NetworkMatchAuthority match = _context != null ? _context.MatchAuthority : null;
            if (match == null)
            {
                return false; // 명부가 아직 안 왔다 — 관전할 대상이 없다
            }
            int actorId = id.Value;
            // 도둑 명부 밖(집주인)이면 거짓, 확정자(탈출·체포·이탈)면 거짓.
            if (!match.TryGetOutcome(actorId, out PersonalOutcome outcome) || outcome != PersonalOutcome.Undetermined)
            {
                return false;
            }
            NetworkRunner runner = match.Runner;
            if (runner == null
                || !runner.TryGetPlayerObject(PlayerRef.FromRaw(actorId), out NetworkObject avatar)
                || avatar == null)
            {
                return false; // 몸이 없는 사람은 관전할 화면이 없다(디스폰 직후의 순간)
            }
            NetworkRestraintAuthority restraint = avatar.GetComponent<NetworkRestraintAuthority>();
            return restraint == null || !restraint.IsRestrained;
        }
    }
}
