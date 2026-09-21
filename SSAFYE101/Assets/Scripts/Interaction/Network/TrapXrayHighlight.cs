using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>안 보이는 함정만 벽 너머로 빛난다</b> — 집주인 화면에서만(사용자 요청 2026-09-21).
    //
    // 집주인은 자기가 깐 함정이 어디 있는지 알아야 하는데, 함정은 작고 바닥·천장에 붙어 있어
    // 방을 하나만 건너가도 어디 뒀는지 잊는다. 그렇다고 늘 빛나게 두면 <b>보이는 함정까지</b>
    // 덧칠돼 화면이 지저분해지고 함정을 숨기는 재미도 준다.
    //
    // 그래서 <b>가려진 것만</b> 표시한다. 화면 밖이거나 벽 뒤면 켜고, 눈에 들어오는 순간 끈다.
    // 금고 표시(SafeHighlightView)와 나란한 장치지만 조건이 다르다 — 금고는 준비 60초 동안만
    // 빛나고 가려짐을 보지 않으며, 함정은 시간 제한 없이 가려짐만 본다(사용자 확정 2026-09-21:
    // "금고는 1분간만 빛나지만 함정은 시야에 안 들어오면 계속 빛나").
    //
    // <b>표시는 함정의 자식이 아니라 씬 뿌리에 둔다.</b> 함정 프리팹의 연출 코드가 자식을 훑어
    // 끄고 키우기 때문이다 — 바닥붕괴의 HideLid·FitLidToHole 이 「렌더러가 있는 자식」을 대상으로
    // 도는데, 표시를 자식으로 달면 그 그물에 같이 걸린다. 뿌리에 두고 매 프레임 자리만 따라간다.
    //
    // <b>판정은 한 줄도 건드리지 않는다.</b> 콜라이더도 없고 그림자도 만들지 않는 표시 전용이다.
    [DisallowMultipleComponent]
    public sealed class TrapXrayHighlight : MonoBehaviour
    {
        // 벽을 뚫고 그리는 재질(ZTest Always). 금고 표시가 쓰는 것을 그대로 빌려 쓰되 색만 바꾼다 —
        // 셰이더를 이름으로 찾으면 빌드에서 스트립될 수 있어 <b>참조로</b> 든다.
        [SerializeField] private Material _xrayMaterial;

        // 함정 표시 색. 금고(금색)와 갈라 둔다 — 두 표시가 한 화면에 뜨면 뭐가 뭔지 알아야 한다.
        [SerializeField] private Color _color = new Color(1f, 0.35f, 0.18f, 0.8f);

        // 시야를 막는 것으로 볼 층. 비워 두면 전부 — 사람 몸은 트리거가 아니라 막는 쪽이므로
        // 남이 앞을 가려도 「안 보인다」가 된다. 그것이 뜻에 맞다.
        [SerializeField] private LayerMask _sightBlockingLayers = ~0;

        // 몇 초마다 다시 볼지. 매 프레임 레이를 쏠 이유가 없다 — 함정은 움직이지 않고 사람 눈도
        // 이 정도 지연은 못 읽는다.
        [SerializeField, Min(0f)] private float _recheckSeconds = 0.1f;

        // 표시 상자를 함정 크기보다 얼마나 키울지(m). 바닥에 납작하게 붙은 함정도 보이게 한다.
        [SerializeField, Min(0f)] private float _paddingMeters = 0.25f;

        // 표시 상자의 최소 한 변(m). 바나나처럼 작은 것은 실제 크기로 그리면 벽 너머에서 안 보인다.
        [SerializeField, Min(0.1f)] private float _minimumSizeMeters = 0.8f;

        // <b>함정 모양 그대로 비친다</b>(사용자 지적 2026-09-21 "모양 그대로 비춰줘야지"). 복제를
        // 세우는 수법은 금고 표시와 공용이다 — XrayMirror 의 주석에 이유가 다 적혀 있다.
        private readonly Dictionary<NetworkPlacedTrapAuthority, XrayMirror> _markers =
            new Dictionary<NetworkPlacedTrapAuthority, XrayMirror>();
        private readonly List<NetworkPlacedTrapAuthority> _gone = new List<NetworkPlacedTrapAuthority>();

        private InteractionLedgerContext _context;
        private Material _materialInstance;
        private float _nextCheckTime;
        private readonly Plane[] _frustum = new Plane[6];

        private void OnDestroy()
        {
            foreach (KeyValuePair<NetworkPlacedTrapAuthority, XrayMirror> pair in _markers)
            {
                pair.Value.Clear();
            }
            _markers.Clear();
            if (_materialInstance != null)
            {
                Destroy(_materialInstance);
            }
        }

        // Render 가 아니라 LateUpdate 인 이유: 이것은 네트워크 물이 아니라 화면 표시다. 카메라가
        // 그 프레임의 자리를 잡은 뒤에 재야 「지금 보이는가」가 맞는다.
        private void LateUpdate()
        {
            Camera camera = LocalEye();
            if (camera == null || !IsLocalHomeowner())
            {
                HideAll();
                return;
            }

            bool recheck = Time.time >= _nextCheckTime;
            if (recheck)
            {
                _nextCheckTime = Time.time + _recheckSeconds;
                GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            }

            IReadOnlyList<NetworkPlacedTrapAuthority> live = NetworkPlacedTrapAuthority.Live;
            for (int i = 0; i < live.Count; i++)
            {
                NetworkPlacedTrapAuthority trap = live[i];
                if (trap == null || trap.gameObject.scene != gameObject.scene)
                {
                    continue;   // 다른 씬(멀티 피어 검증)의 함정이 섞이지 않게
                }
                // 터진 함정은 더 이상 숨은 것이 아니다 — 잔해와 구멍이 그 자리를 말해 준다.
                if (!trap.IsArmed)
                {
                    SetVisible(trap, false);
                    continue;
                }
                if (!recheck)
                {
                    continue;
                }
                Bounds box = TrapBounds(trap);
                XrayMirror marker = EnsureMarker(trap);
                if (marker == null)
                {
                    continue;
                }
                marker.Follow();   // 움직이는 아트(주먹 기계)도 따라간다 — 재는 주기와 같이 돈다
                marker.SetVisible(!IsSeen(camera, box, trap));
            }

            PruneGone();
        }

        // 화면 안에 들어와 있고 가리는 것이 없으면 「보인다」.
        //
        // 대상점은 상자 가운데 하나다. 모서리까지 재면 「벽 틈으로 귀퉁이만 보이는」 경우에 표시가
        // 깜빡이는데, 그것은 도움이 아니라 소음이다.
        private bool IsSeen(Camera camera, Bounds box, NetworkPlacedTrapAuthority trap)
        {
            if (!GeometryUtility.TestPlanesAABB(_frustum, box))
            {
                return false;   // 화면 밖 — 고개를 돌려야 찾는다
            }
            Vector3 eye = camera.transform.position;
            Vector3 target = box.center;
            // <b>러너의 물리 씬으로 쏜다.</b> 전역 Physics 는 러너가 여럿인 구성에서 <b>다른(빈) 씬</b>을
            // 본다 — 이 프로젝트가 곳곳에 같은 주석을 달아 둔 그 함정이다(AimProbe·FlourFallColumn·
            // FloorCollapseView). 전역으로 재면 <b>벽이 없는 것</b>으로 나와 언제나 「보인다」가 되고,
            // 표시가 한 번도 켜지지 않는다(실측 2026-09-21: 전역 none / 러너 씬 Walls_005).
            NetworkRunner runner = LocalRunner();
            if (runner == null)
            {
                return true;
            }
            // <b>두 점을 본다 — 윗면과 가운데.</b> 하나만 보면 바닥에 납작한 함정에서 어긋난다
            // (실기 2026-09-21 "시야에 있는데 붉더라"). 상자 가운데는 바닥 높이라, 눈에서 비스듬히
            // 내려 쏘면 <b>함정 바로 앞 바닥 타일</b>에 먼저 맞아 가려진 것으로 읽혔다.
            Vector3 top = new Vector3(box.center.x, box.max.y, box.center.z);
            return HasLineOfSight(runner, eye, top, trap) || HasLineOfSight(runner, eye, target, trap);
        }

        // 눈에서 대상점까지 막는 것이 없는가.
        //
        // 양 끝을 조금씩 잘라낸다. <b>앞쪽</b>은 내 몸을 벗어나려고(카메라가 캡슐 안에 있다),
        // <b>뒤쪽</b>은 함정이 놓인 바닥·벽을 가림으로 세지 않으려고 — 부착면은 언제나 대상점
        // 바로 뒤에 있으므로 그것까지 재면 벽·천장 함정은 영영 가려진 것이 된다.
        private const float NearSkipMeters = 0.35f;
        private const float FarSkipMeters = 0.3f;

        private bool HasLineOfSight(NetworkRunner runner, Vector3 eye, Vector3 target,
            NetworkPlacedTrapAuthority trap)
        {
            Vector3 ray = target - eye;
            float distance = ray.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }
            Vector3 dir = ray / distance;
            float reach = distance - NearSkipMeters - FarSkipMeters;
            if (reach <= 0f)
            {
                return true;   // 코앞이다 — 가릴 자리가 없다
            }
            if (!runner.GetPhysicsScene().Raycast(eye + dir * NearSkipMeters, dir, out RaycastHit hit,
                    reach, _sightBlockingLayers, QueryTriggerInteraction.Ignore))
            {
                return true;   // 막는 것이 없다
            }
            // 함정 자신에 맞은 것은 가림이 아니다.
            return hit.collider != null
                   && hit.collider.GetComponentInParent<NetworkPlacedTrapAuthority>() == trap;
        }

        // <b>내 눈은 내 아바타에 달린 카메라다.</b>
        //
        // Camera.main 을 쓰면 안 된다 — MainCamera 태그가 <b>한 씬에 여럿</b> 있다(실측 2026-09-21:
        // 경기 씬에서 두 개, 하나는 내 아바타의 것이고 다른 하나가 57m 떨어져 있었다). 유니티는 그중
        // 먼저 찾은 것을 주므로, 가려짐을 <b>엉뚱한 자리에서</b> 재고 표시가 켜지지 않았다.
        //
        // 그래서 러너에게 내 아바타를 물어 그 밑의 카메라를 쓴다(ActorSnapshotProbe 와 같은 문법).
        // 못 찾으면 Camera.main 으로 물러서되, 그때도 아바타가 없는 상황이라 표시할 것도 없다.
        private Camera LocalEye()
        {
            NetworkRunner runner = LocalRunner();
            if (runner != null && runner.LocalPlayer != PlayerRef.None
                && runner.TryGetPlayerObject(runner.LocalPlayer, out NetworkObject avatar) && avatar != null)
            {
                if (_eye == null || !_eye.transform.IsChildOf(avatar.transform))
                {
                    _eye = avatar.GetComponentInChildren<Camera>(includeInactive: false);
                }
                if (_eye != null)
                {
                    return _eye;
                }
            }
            return Camera.main;
        }

        private Camera _eye;

        private bool IsLocalHomeowner()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
                if (_context == null)
                {
                    return false;
                }
            }
            NetworkRunner runner = LocalRunner();
            if (runner == null || runner.LocalPlayer == PlayerRef.None)
            {
                return false;
            }
            return _context.TryGetRole(ActorIds.From(runner.LocalPlayer), out PlayerRole role)
                   && role == PlayerRole.Homeowner;
        }

        // 이 씬에서 도는 러너. 함정에서 빌려 온다 — 이 컴포넌트는 네트워크 물이 아니라 제 러너가 없다.
        private NetworkRunner LocalRunner()
        {
            IReadOnlyList<NetworkPlacedTrapAuthority> live = NetworkPlacedTrapAuthority.Live;
            for (int i = 0; i < live.Count; i++)
            {
                NetworkPlacedTrapAuthority trap = live[i];
                if (trap != null && trap.Runner != null && trap.gameObject.scene == gameObject.scene)
                {
                    return trap.Runner;
                }
            }
            return null;
        }

        // 함정이 차지한 자리. 렌더러를 합쳐 재되 최소 크기 아래로는 내려가지 않는다.
        private Bounds TrapBounds(NetworkPlacedTrapAuthority trap)
        {
            var box = new Bounds(trap.transform.position, Vector3.zero);
            bool any = false;
            Renderer[] renderers = trap.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                {
                    continue;
                }
                // <b>파티클은 함정의 모양이 아니다 — 그리고 비어 있으면 원점을 가리킨다.</b>
                //
                // 밀가루 포대에 Burst·Cloud·Halo 세 파티클이 달려 있는데, 입자가 하나도 없는 동안
                // ParticleSystemRenderer.bounds 는 <b>월드 원점에 크기 0</b>인 상자다(유니티 동작,
                // 실측 2026-09-21). 그것을 Encapsulate 하면 이 상자가 <b>함정에서 월드 원점까지</b>
                // 늘어난다 — 실측한 프리팹에서 16×51×2.2m 가 나왔다.
                //
                // 그러면 가림 판정이 겨누는 상자 가운데가 <b>천장이 아니라 바닥 속 어딘가</b>가 되어
                // 언제나 막힌 것으로 읽혔다. 눈앞의 밀가루가 계속 주황색이던 이유가 이것이다
                // (사용자 스크린샷 2026-09-21 12:02, 회수 프롬프트까지 떠 있는데 빛났다).
                //
                // 빈 상자는 어떤 렌더러든 같은 사고를 내므로 크기로도 한 번 거른다.
                if (renderers[i] is ParticleSystemRenderer
                    || renderers[i].bounds.size.sqrMagnitude <= 0.0000001f)
                {
                    continue;
                }
                if (any)
                {
                    box.Encapsulate(renderers[i].bounds);
                }
                else
                {
                    box = renderers[i].bounds;
                    any = true;
                }
            }
            box.Expand(_paddingMeters * 2f);
            Vector3 size = box.size;
            size.x = Mathf.Max(size.x, _minimumSizeMeters);
            size.y = Mathf.Max(size.y, _minimumSizeMeters);
            size.z = Mathf.Max(size.z, _minimumSizeMeters);
            box.size = size;
            return box;
        }

        private XrayMirror EnsureMarker(NetworkPlacedTrapAuthority trap)
        {
            if (_markers.TryGetValue(trap, out XrayMirror existing) && existing.IsAlive())
            {
                return existing;
            }
            if (existing != null)
            {
                existing.Clear();   // 아트가 바뀌었다(교체·파괴) — 다시 세운다
                _markers.Remove(trap);
            }
            if (_xrayMaterial == null)
            {
                return null;   // 재질이 안 배선됐다 — 조용히 아무것도 안 그린다
            }
            if (_materialInstance == null)
            {
                _materialInstance = new Material(_xrayMaterial);
                if (_materialInstance.HasProperty("_Color"))
                {
                    _materialInstance.SetColor("_Color", _color);
                }
            }
            XrayMirror mirror = XrayMirror.Build(trap.transform, _materialInstance, gameObject.scene);
            if (mirror.Count == 0)
            {
                return null;   // 그릴 것이 없다(렌더러가 다 꺼진 함정)
            }
            _markers[trap] = mirror;
            return mirror;
        }

        private void SetVisible(NetworkPlacedTrapAuthority trap, bool on)
        {
            if (_markers.TryGetValue(trap, out XrayMirror marker))
            {
                marker.SetVisible(on);
            }
        }

        private void HideAll()
        {
            foreach (KeyValuePair<NetworkPlacedTrapAuthority, XrayMirror> pair in _markers)
            {
                pair.Value.SetVisible(false);
            }
        }

        // 사라진 함정의 표시를 거둔다 — 회수·발동 어느 쪽으로 없어져도 여기로 온다.
        private void PruneGone()
        {
            _gone.Clear();
            foreach (KeyValuePair<NetworkPlacedTrapAuthority, XrayMirror> pair in _markers)
            {
                if (pair.Key == null || !pair.Key.isActiveAndEnabled)
                {
                    _gone.Add(pair.Key);
                }
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                if (_markers.TryGetValue(_gone[i], out XrayMirror marker))
                {
                    marker.Clear();
                }
                _markers.Remove(_gone[i]);
            }
        }
    }
}
