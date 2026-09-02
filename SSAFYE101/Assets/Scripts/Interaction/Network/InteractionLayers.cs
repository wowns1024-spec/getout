using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 상호작용이 쓰는 물리 레이어의 기본값 — 인스펙터 마스크가 비어 있을 때의 해석.
    //
    // 맵 층이 벽·바닥을 "Environment" 레이어에 둔다(Leveldesign 확정, 2026-09-02).
    // 시야 검사(벽 너머 상호작용 차단)와 바닥 측정(드롭·설치 자리)이 그 레이어를 봐야
    // 하는데, 어댑터가 붙은 프리팹이 열 곳을 넘고 아바타 프리팹은 Player 소유라 마스크를
    // 인스펙터마다 넣는 대신 여기서 기본값을 준다. 비워두면 Environment, 채우면 그 값.
    //
    // 레이어 이름이 프로젝트에 없으면(TagManager 미수신·단독 검증 씬) 마스크 0 = 검사
    // 없음으로 물러난다 — 벽이 없는 씬에서 벽 검사를 만들어내지 않는다. 한 번만 경고한다.
    public static class InteractionLayers
    {
        public const string EnvironmentLayerName = "Environment";

        private static bool _resolved;
        private static int _environmentMask;

        public static int EnvironmentMask
        {
            get
            {
                if (!_resolved)
                {
                    _resolved = true;
                    _environmentMask = LayerMask.GetMask(EnvironmentLayerName);
                    if (_environmentMask == 0)
                    {
                        Debug.LogWarning($"[InteractionLayers] '{EnvironmentLayerName}' 레이어가 프로젝트에 없다 — 시야·바닥 검사 없이 진행한다(TagManager 수신 전이거나 단독 검증 씬)");
                    }
                }
                return _environmentMask;
            }
        }

        // 인스펙터 값이 비어 있으면 Environment. 시야 차단·바닥 측정 공용.
        public static LayerMask Resolve(LayerMask configured)
        {
            return configured.value != 0 ? configured : (LayerMask)EnvironmentMask;
        }
    }
}
