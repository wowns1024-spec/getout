using Fusion;
using UnityEngine;
using GetOut.Core;

namespace GetOut.Interaction.Network
{
    // 어댑터 공통 스냅샷 구성 — 거리·시야는 실측하고 역할·장비는 컨텍스트가 공급한다.
    // 모든 기믹 어댑터가 이 한 곳을 지나야 "같은 사실 위에서 판정한다"가 성립한다.
    //
    // 거짓 반환 = 역할 미확정(Unassigned)·명부 부재 — 호출자가 요청 거부(시작)나
    // 자격 상실 취소(지속)로 처리한다.
    public static class ActorSnapshotProbe
    {
        public static bool TryBuild(
            NetworkRunner runner,
            InteractionLedgerContext context,
            PlayerRef player,
            Vector3 targetPosition,
            Transform ignoreRoot,
            LayerMask sightBlockingLayers,
            float sightProbeHeight,
            float matchElapsedSeconds,
            out ActorSnapshot snapshot,
            Vector3 sightTargetNormal = default)
        {
            // 대상점을 어느 방향으로 올려 쏠지. 기본은 월드 up(문·금고 등 바닥 원점 대상). 설치된 함정처럼 대상이
            // 천장·벽에 붙으면 부착면 법선(방을 향한 쪽)을 넘겨 준다 — 안 그러면 목표점이 천장 위로 나가 천장에 막힌다.
            Vector3 targetNormal = sightTargetNormal == Vector3.zero ? Vector3.up : sightTargetNormal;
            int actorId = ActorIds.From(player);
            // 거리 실측. 아바타가 없으면(접속 종료 등) 거리 무한대 → 거리 이탈로 수렴.
            float distance = float.MaxValue;
            bool hasLineOfSight = true;
            if (runner.TryGetPlayerObject(player, out NetworkObject avatar) && avatar != null)
            {
                Vector3 eye = avatar.transform.position + Vector3.up * sightProbeHeight;
                // 아바타 원점은 캡슐 중심(바닥 +1.0)이고 대상점은 대개 바닥 원점이라, 유효 거리 3m는
                // 수평으로 약 2.8m다. 의도된 여유이지 오차가 아니다 — 튜닝값(3)은 이 기준으로 맞춰졌다.
                distance = Vector3.Distance(avatar.transform.position, targetPosition);
                // 시야 = 눈높이→대상 환경 장애물 라인캐스트. "플레이어 충돌체 제외" 기준은
                // 마스크에 플레이어 레이어를 넣지 않는 것으로 표현한다. 빈 마스크면 통과값.
                // 러너의 물리 씬으로 쏜다 — 멀티피어 모드는 러너마다 물리 씬이 따로라
                // 전역 Physics는 아무것도 못 맞힌다(에디터 실측 2026-09-02).
                //
                // 대상점도 같은 높이로 올린다 — 어댑터의 transform.position은 바닥 원점(문 경첩·
                // 금고 밑면)이라 눈높이에서 바닥점으로 내려 쏘면 바닥이나 대상 자기 몸에 걸린다.
                // 대상 자신의 콜라이더(문짝·금고 몸체)는 시야를 막는 장애물이 아니다 — 무시한다.
                hasLineOfSight = HasLineOfSight(runner, eye, targetPosition + targetNormal * sightProbeHeight,
                    ignoreRoot, avatar.transform, sightBlockingLayers);
            }

            // 컨텍스트 미배선이면 [테스트전용] 통과값 경로(역할 Thief·장비 None — 단독 검증
            // 씬 보존. None은 장비 조건 기믹에선 전부-거부값).
            PlayerRole role = PlayerRole.Thief;
            EquipmentFlags equipment = EquipmentFlags.None;
            IncapacitationKind incapacitation = IncapacitationKind.None;
            if (context != null)
            {
                if (!context.TryGetRole(actorId, out role))
                {
                    snapshot = default;
                    return false;
                }
                equipment = context.Equipment.GetEquipmentFlags(actorId);
                // 상태이상은 종류까지 컨텍스트 공급자(Player 조회 계약 브리지)가 답한다.
                // 거짓이면 None — 상태 없음과 아바타 부재를 같은 값으로 받는다.
                context.IncapacitationSource.TryGetIncapacitation(actorId, out incapacitation);
            }

            snapshot = new ActorSnapshot(
                actorId,
                role,
                distance,
                hasLineOfSight,
                incapacitation,
                matchElapsedSeconds,
                equipment);
            return true;
        }

        private static readonly RaycastHit[] SightHits = new RaycastHit[16];

        // 시야 기준 한 곳 — 스냅샷과 근접 명중(릴레이)이 같은 기준을 쓴다: 플레이어 몸(ignoreRoot·actorRoot) 제외,
        // 마스크 레이어(기본 Environment)의 장애물만 막는다.
        public static bool HasLineOfSight(
            NetworkRunner runner, Vector3 eye, Vector3 target, Transform ignoreRoot, Transform actorRoot, LayerMask mask)
        {
            Vector3 toTarget = target - eye;
            float length = toTarget.magnitude;
            if (length <= 0f)
            {
                return true;
            }
            int count = runner.GetPhysicsScene().Raycast(
                eye, toTarget / length, SightHits, length, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = SightHits[i].transform;
                if (ignoreRoot != null && hit.IsChildOf(ignoreRoot))
                {
                    continue;
                }
                if (actorRoot != null && hit.IsChildOf(actorRoot))
                {
                    continue;
                }
                return false;
            }
            return true;
        }
    }
}
