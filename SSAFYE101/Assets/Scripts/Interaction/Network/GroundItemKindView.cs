using System;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바닥 장비 종류별 외형 뷰 — 복제되는 Kind를 읽어 해당 종류의 외형만 켠다.
    //
    // 판정·장부는 건드리지 않는 표시 전용 층이다(함정 은닉 뷰와 같은 성격).
    // Kind는 HostInitialize 이후 불변이지만, 클라이언트에는 스폰 직후 복제가
    // 아직 도착하지 않았을 수 있어 Render에서 싼 비교로 따라잡는다.
    [RequireComponent(typeof(NetworkGroundItemAuthority))]
    public sealed class GroundItemKindView : NetworkBehaviour
    {
        [Serializable]
        private struct KindVisual
        {
            public EquipmentKind Kind;
            public GameObject Root;
        }

        [SerializeField] private KindVisual[] _visuals;

        // 배선되지 않은 Kind가 오면 이걸 켠다 — 아무것도 안 보이는 것보다
        // 자리 표시가 남는 쪽이 검증 씬에서 진단하기 쉽다.
        [SerializeField] private GameObject _fallback;

        private NetworkGroundItemAuthority _item;
        private int _appliedKind = -1;

        public override void Spawned()
        {
            _item = GetComponent<NetworkGroundItemAuthority>();
            _appliedKind = -1;
            Apply();
        }

        public override void Render()
        {
            Apply();
        }

        private void Apply()
        {
            int kind = (int)_item.Kind;
            if (kind == _appliedKind)
            {
                return;
            }
            _appliedKind = kind;

            bool matched = false;
            for (int i = 0; i < _visuals.Length; i++)
            {
                bool active = (int)_visuals[i].Kind == kind;
                matched |= active;
                if (_visuals[i].Root != null && _visuals[i].Root.activeSelf != active)
                {
                    _visuals[i].Root.SetActive(active);
                }
            }
            if (_fallback != null && _fallback.activeSelf != !matched)
            {
                _fallback.SetActive(!matched);
            }
        }
    }
}
