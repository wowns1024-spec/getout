using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 돈보따리 실물 표시 — 장부 위치(금고 안·바닥·운반·반출)를 실물의 자리와 보임으로 옮긴다.
    //
    // 어댑터는 드롭 때만 transform.position을 쓴다. 그러면 도둑이 주워도 실물이 바닥
    // 원위치에 남아 보인다. 판정·장부는 건드리지 않는 표시 전용 층이고, 읽는 값은
    // 어댑터가 이미 복제 중인 LocationState·CarrierActorId·HasBeenCarried뿐이다.
    //
    //   금고 안 · 반출  숨김("금고가 열리기 전에는 돈보따리를 획득할 수 없다" — 보이지도 않는다)
    //   바닥(미운반)    금고 안의 돈 형태(_untouchedView) — 금고가 열리며 놓인 자리에 그대로.
    //                  아직 아무도 들지 않았으니 "돈"이지 "보따리"가 아니다. 지폐 다발을 열 맞춰
    //                  쌓은 더미이고, 밑면 한가운데가 뿌리 자리라 금고의 드롭 지점에 그대로 앉는다.
    //   바닥(운반 뒤)   보따리 형태(_view) — 누군가 들었다 놓은 것이라 자루째 바닥에 있다.
    //   운반 중        Host가 뿌리를 운반자 아바타 자리로 매 틱 옮긴다 — NetworkTransform이
    //                  복제하므로 거리·시야 판정이 보는 위치가 운반자와 같아진다.
    //                  <b>그리는 것은 우리가 아니라 손이다</b> — 아래를 보라.
    //
    // <b>운반 중 표시는 손에 든 것 체계가 맡는다(-450).</b> 예전에는 여기서 표시 자식을 운반자 뿌리
    // + 오프셋(등 뒤 어깨 높이)에 붙였다. 그 자리는 1인칭에서 영영 시야 밖이라 「들었는지 본인이
    // 모른다」가 됐고(사용자 지적 2026-09-17), 오프셋 값도 캡슐 보정(-395) 전 뿌리(몸 중앙) 기준이라
    // 지금은 머리 위를 가리킨다.
    //
    // 그래서 운반 중에는 실물 자루를 <b>그리지 않는다.</b> 대신 HeldItemHandView 가 이 자루를 원본으로
    // 손 소켓에 사본을 걸고(CarriedVisual), 1인칭 팔도 같은 값(HeldItem)으로 선다. 자루를 둘로 보이게
    // 하지 않으려면 한쪽은 꺼져 있어야 하고, 실물 쪽이 꺼지는 쪽이다 — 판정이 보는 것은 뿌리의 자리지
    // 렌더러가 아니기 때문이다(뿌리는 그대로 운반자를 따라간다).
    [RequireComponent(typeof(NetworkMoneyBagAuthority))]
    public sealed class MoneyBagCarryView : NetworkBehaviour
    {
        // 보따리 표시 자식 — 비워두면 첫 번째 자식. 뿌리를 직접 옮기지 않는 이유는 클라이언트의
        // 뿌리 transform을 NetworkTransform이 매 Render 덮어쓰기 때문이다.
        [SerializeField] private Transform _view;
        // 비워두면 표시 자식 아래 렌더러 전체.
        [SerializeField] private Renderer[] _renderers;
        // 미운반 표시 자식(금고 안의 돈) — 비워두면 바닥에서도 보따리 형태를 쓴다.
        [SerializeField] private Transform _untouchedView;
        [SerializeField] private Renderer[] _untouchedRenderers;
        private Collider[] _colliders = System.Array.Empty<Collider>();
        // 운반 중 뿌리를 운반자 어디에 둘지 — 표시가 아니라 <b>판정이 보는 자리</b>다(거리·시야).
        // 몸 한가운데면 충분하다. 손에 보이는 자루는 HeldItemHandView 가 따로 건다.
        [SerializeField] private Vector3 _carryLocalOffset = new Vector3(0f, 0.9f, 0f);

        // 손에 걸 원본 — HeldItemHandView 가 사본을 떠 간다(실물을 옮기지 않는 이유는 뿌리가
        // NetworkTransform 의 것이고 판정도 그 자리를 보기 때문이다).
        public GameObject CarriedVisual => _view != null ? _view.gameObject : null;

        private NetworkMoneyBagAuthority _moneyBag;
        private Vector3 _viewRestLocalPosition;
        private Quaternion _viewRestLocalRotation;

        public override void Spawned()
        {
            _moneyBag = GetComponent<NetworkMoneyBagAuthority>();
            if (_view == null && transform.childCount > 0)
            {
                _view = transform.GetChild(0);
            }
            if (_view != null)
            {
                _viewRestLocalPosition = _view.localPosition;
                _viewRestLocalRotation = _view.localRotation;
            }
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = (_view != null ? _view : transform).GetComponentsInChildren<Renderer>(includeInactive: true);
            }
            // 운반 중엔 실체 콜라이더를 끈다 — 운반 위치(등 뒤)가 아바타 캡슐 안이라 켜 두면
            // 캐릭터 컨트롤러를 매 틱 밀어내 가만히 서도 미끄러진다(실측 2026-09-04).
            _colliders = GetComponentsInChildren<Collider>(includeInactive: true);
            if (_untouchedView != null && (_untouchedRenderers == null || _untouchedRenderers.Length == 0))
            {
                _untouchedRenderers = _untouchedView.GetComponentsInChildren<Renderer>(includeInactive: true);
            }
        }

        // Host — 뿌리를 운반자에 붙여 복제 위치와 판정 위치를 운반자와 맞춘다.
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _moneyBag.Location != MoneyBagLocation.Carried)
            {
                return;
            }
            if (TryGetCarrier(out Transform carrier))
            {
                transform.SetPositionAndRotation(carrier.TransformPoint(_carryLocalOffset), carrier.rotation);
            }
        }

        // 전 피어 — 보임과 표시 자식의 부착.
        public override void Render()
        {
            MoneyBagLocation location = _moneyBag.Location;
            bool solid = location != MoneyBagLocation.Carried;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null && _colliders[i].enabled != solid)
                {
                    _colliders[i].enabled = solid;
                }
            }
            bool untouchedOnGround = location == MoneyBagLocation.OnGround
                && !_moneyBag.HasBeenCarried && _untouchedView != null;
            SetVisible(_untouchedRenderers, untouchedOnGround);
            // 운반 중에는 끈다 — 그 자루는 손이 그린다(HeldItemHandView, -450).
            SetVisible(_renderers, location == MoneyBagLocation.OnGround && !untouchedOnGround);
            if (_view == null)
            {
                return;
            }
            // 표시 자식은 늘 제자리다. 운반 중에 뿌리가 운반자를 따라가므로 자식도 같이 간다 —
            // 보이지는 않지만 그 자리가 곧 판정이 보는 자리다.
            _view.localPosition = _viewRestLocalPosition;
            _view.localRotation = _viewRestLocalRotation;
        }

        private bool TryGetCarrier(out Transform carrier)
        {
            carrier = null;
            int carrierId = _moneyBag.CarrierActorId;
            if (carrierId == 0 || Runner == null)
            {
                return false;
            }
            if (!Runner.TryGetPlayerObject(PlayerRef.FromRaw(carrierId), out NetworkObject avatar) || avatar == null)
            {
                return false;
            }
            carrier = avatar.transform;
            return true;
        }

        private static void SetVisible(Renderer[] renderers, bool visible)
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled != visible)
                {
                    renderers[i].enabled = visible;
                }
            }
        }
    }
}
