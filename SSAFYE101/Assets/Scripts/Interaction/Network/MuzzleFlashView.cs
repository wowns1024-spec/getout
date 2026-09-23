using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>총구 섬광과 탄선</b> — 쏘면 총구가 번쩍이고 시선 방향으로 선이 그어진다(사용자 요청 2026-09-21
    // "반동은 있는데 이펙트가 없으니 심심하다").
    //
    // 부착은 HeldItemHandView·AimProbe 와 같은 GetOrAttach 다. <b>모든 피어에서 돈다</b> — 공격 순번이
    // 복제 상태라 남의 아바타에서도 읽히고, 그래서 남이 쏘는 것도 내 화면에 보인다. 판정·장부는 건드리지
    // 않는 표시 전용 층이다(HeldItemHandView 와 같은 성격).
    //
    // <b>에셋을 요구하지 않는다.</b> 빛과 선분만 쓰고 재질은 코드가 만든다 — 아바타 프리팹은 Player 것이라
    // 거기에 이펙트 슬롯을 파 달라고 부탁하지 않아도 되게 했다. 셰이더는 스프라이트 기본을 쓴다(빌드에서
    // 항상 포함되는 것이라 스트리핑에 안 날아간다).
    //
    // <b>탄선은 눈속임이다.</b> 실제 명중은 Host 가 정하고 복제되지 않는다. 여기서는 각 피어가 제
    // 물리로 한 번 쏴 길이만 정한다 — 틀려도 그림만 조금 다를 뿐 판정에는 닿지 않는다.
    [DisallowMultipleComponent]
    public sealed class MuzzleFlashView : MonoBehaviour
    {
        // 섬광이 살아 있는 시간. 길면 총이 계속 타오르는 것처럼 보인다.
        private const float FlashSeconds = 0.09f;

        // 탄선은 섬광보다 조금 더 남는다 — 어디로 쐈는지 눈이 따라갈 시간을 준다.
        private const float TracerSeconds = 0.09f;

        private const float TracerMaxMeters = 40f;

        // <b>굵게 잡는다</b>(사용자 지적 2026-09-21 "3인칭에서 안 보인다"). 3.5cm 짜리 선은
        // 멀리서 보면 한 픽셀도 안 된다. 총알이 아니라 <b>궤적이 읽히는 굵기</b>여야 한다.
        //
        // 섬광 판은 뺐다(사용자 결정 2026-09-22 "네모로 퍼지는 거 지우고 일직선만"). 텍스처가
        // 없는 판이라 빛덩이가 아니라 사각형으로 보였다. 이제 빛과 선이 전부다.
        private const float TracerWidth = 0.11f;


        // 총구를 못 찾았을 때 눈앞 이만큼에 낸다.
        private const float FallbackMuzzleMeters = 0.45f;

        // <b>테이저 파랑, 마취총 주황</b>(사용자 확정 2026-09-22).
        //
        // 아이콘 색을 근거로 반대로 넣었다가 되돌렸다 — status-taser 가 주황인 것은 그것이
        // 무기 색이 아니라 「맞았다」를 알리는 상태 표시라서다. 무기 색의 정본은 이 줄이다.
        private static readonly Color TranqColor = new Color(1f, 0.42f, 0.02f);    // 마취총 — 주황
        private static readonly Color TaserColor = new Color(0.12f, 0.45f, 1f);    // 테이저 — 파랑

        private InteractionInputRelay _state;
        private HeldItemHandView _hand;
        private AimProbe _aim;

        private static Material _sharedFlashMaterial;

        private Light _flash;
        private LineRenderer _tracer;

        private byte _lastSequence;
        private bool _hasSequence;
        private float _flashLeft;
        private float _tracerLeft;
        private float _flashPeak;

        public static MuzzleFlashView GetOrAttach(GameObject avatar)
        {
            if (avatar == null)
            {
                return null;
            }
            MuzzleFlashView view = avatar.GetComponent<MuzzleFlashView>();
            return view != null ? view : avatar.AddComponent<MuzzleFlashView>();
        }

        private void Awake()
        {
            _state = GetComponent<InteractionInputRelay>();
            _hand = HeldItemHandView.GetOrAttach(gameObject);
            _aim = AimProbe.GetOrAttach(gameObject);
        }

        // LateUpdate 인 이유는 손 표시와 같다 — 총 모형의 자리가 이 프레임에 막 정해지므로,
        // 그 전에 총구를 재면 한 프레임 뒤처진 자리에 섬광이 뜬다.
        private void LateUpdate()
        {
            if (_state == null)
            {
                _state = GetComponent<InteractionInputRelay>();
                if (_state == null)
                {
                    return;
                }
            }
            // 숨은 러너(에디터 멀티피어)의 사본은 쏘지 않는다 — 광원·탄선이 런타임 생성이라 가시성 링크가 없어
            // 보이는 러너 것과 겹쳐 두 배로 밝았다(감사 2026-09-22 F1). 빌드는 러너가 하나라 무관하다.
            NetworkObject owner = GetComponent<NetworkObject>();
            if (owner != null && owner.Runner != null && !owner.Runner.GetVisible())
            {
                Decay();
                return;
            }
            TrackShot();
            Decay();
        }

        private void TrackShot()
        {
            byte now = _state.AttackSequence;
            if (!_hasSequence)
            {
                // 첫 관찰은 기준만 잡는다 — 늦게 합류한 피어에서 과거의 발사가 한 번 터지지 않게.
                _lastSequence = now;
                _hasSequence = true;
                return;
            }
            if (now == _lastSequence)
            {
                return;
            }
            _lastSequence = now;

            HeldItemKind weapon = _state.AttackWeapon;
            if (weapon != HeldItemKind.TranquilizerGun && weapon != HeldItemKind.TaserGun)
            {
                return;   // 근접은 휘두름이 따로 있다
            }
            // <b>밝기를 낮춘다</b>(사용자 지적 2026-09-22 "주황이 뭔지 모르노 — 처음엔 잘했더만").
            //
            // 색이 안 나온 것은 RGB 가 아니라 세기 탓이었다. 가산 합성에 광원 14~16 을 얹으면
            // 채널이 전부 1 을 넘겨 <b>흰색으로 날아간다</b> — 처음 밝기 4 일 때 주황이 보였던
            // 이유가 그것이다. 색이 읽히는 선까지만 준다.
            Fire(weapon == HeldItemKind.TaserGun ? TaserColor : TranqColor,
                weapon == HeldItemKind.TaserGun ? 6f : 5f);
        }

        private void Fire(Color color, float intensity)
        {
            if (_aim == null)
            {
                _aim = AimProbe.GetOrAttach(gameObject);
                if (_aim == null)
                {
                    return;
                }
            }
            Vector3 direction = _aim.Direction;
            Vector3 muzzle = MuzzlePoint(direction);

            EnsureParts();

            _flash.transform.position = muzzle;
            _flash.color = color;
            _flashPeak = intensity;
            _flashLeft = FlashSeconds;
            _flash.enabled = true;

            float length = TracerLength(muzzle, direction);
            _tracer.SetPosition(0, muzzle);
            _tracer.SetPosition(1, muzzle + direction * length);
            // 가산이라 알파가 곧 세기다. 1 로 두면 겹치는 화소가 흰색으로 포화된다.
            _tracer.startColor = new Color(color.r, color.g, color.b, 0.75f);
            _tracer.endColor = new Color(color.r, color.g, color.b, 0.12f);
            _tracerLeft = TracerSeconds;
            _tracer.enabled = true;
        }

        // 총구 = 손에 든 모형에서 <b>겨누는 방향으로 가장 멀리 나간 점</b>. 모형마다 축이 달라도
        // 이 방법이면 총열 끝이 잡힌다. 모형이 없으면(1인칭에서 숨겼을 때 등) 눈앞으로 물러선다.
        private Vector3 MuzzlePoint(Vector3 direction)
        {
            Vector3 eye = _aim.Origin;
            GameObject model = _hand != null ? _hand.CurrentModel : null;
            if (model == null)
            {
                return eye + direction * FallbackMuzzleMeters;
            }
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(false);
            if (renderers == null || renderers.Length == 0)
            {
                return eye + direction * FallbackMuzzleMeters;
            }
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            // 모형 중심에서 겨눈 쪽 경계까지. extents 를 방향에 투영하면 상자의 그 방향 반지름이다.
            Vector3 e = bounds.extents;
            float reach = Mathf.Abs(direction.x) * e.x + Mathf.Abs(direction.y) * e.y + Mathf.Abs(direction.z) * e.z;
            return bounds.center + direction * reach;
        }

        // <b>러너의 물리 씬으로 잰다.</b> 멀티피어 모드(빌드도 그렇다)에서 집과 아바타는 러너의 물리 씬에
        // 있어 기본 씬의 Physics.Raycast 는 아무것도 못 맞힌다 — 그래서 선이 늘 최대 길이로 그어져
        // <b>벽을 뚫고 나갔다</b>(사용자 보고 2026-09-22 "이펙트가 벽을 뚫네"). PlayerMovementController 가
        // 같은 이유로 러너 물리를 쓴다. 가장 가까운 <b>남의</b> 것을 고른다 — 첫 명중 하나만 보면 총구가
        // 제 몸 안에서 시작할 때 제 콜라이더에 막혀 다시 최대 길이가 된다.
        private static readonly RaycastHit[] TracerScratch = new RaycastHit[16];

        private float TracerLength(Vector3 muzzle, Vector3 direction)
        {
            if (!_aim.TryGetPhysicsScene(out PhysicsScene physics))
            {
                return TracerMaxMeters;
            }
            int count = physics.Raycast(muzzle, direction, TracerScratch, TracerMaxMeters, ~0, QueryTriggerInteraction.Ignore);
            float nearest = TracerMaxMeters;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = TracerScratch[i];
                if (hit.transform == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                }
            }
            return nearest;
        }

        private void Decay()
        {
            if (_flashLeft > 0f)
            {
                _flashLeft -= Time.deltaTime;
                float t = Mathf.Clamp01(_flashLeft / FlashSeconds);
                // 제곱으로 떨어뜨린다 — 선형이면 꺼질 때가 흐리멍덩하다.
                _flash.intensity = _flashPeak * t * t;
                if (_flashLeft <= 0f)
                {
                    _flash.enabled = false;
                }
            }
            if (_tracerLeft > 0f)
            {
                _tracerLeft -= Time.deltaTime;
                float t = Mathf.Clamp01(_tracerLeft / TracerSeconds);
                _tracer.widthMultiplier = TracerWidth * t;
                if (_tracerLeft <= 0f)
                {
                    _tracer.enabled = false;
                }
            }
        }

        private void EnsureParts()
        {
            if (_flash == null)
            {
                var go = new GameObject("MuzzleFlash");
                go.transform.SetParent(transform, false);
                _flash = go.AddComponent<Light>();
                _flash.type = LightType.Point;
                _flash.range = 14f;
                _flash.shadows = LightShadows.None;   // 한 프레임짜리 빛에 그림자는 낭비다
                _flash.intensity = 0f;
                _flash.enabled = false;
            }
            if (_tracer == null)
            {
                var go = new GameObject("ShotTracer");
                go.transform.SetParent(transform, false);
                _tracer = go.AddComponent<LineRenderer>();
                _tracer.positionCount = 2;
                _tracer.useWorldSpace = true;
                _tracer.numCapVertices = 2;
                _tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _tracer.receiveShadows = false;
                _tracer.textureMode = LineTextureMode.Stretch;
                _tracer.alignment = LineAlignment.View;
                // 총구가 굵고 끝으로 갈수록 가늘어진다 — 평행한 띠보다 쏜 방향이 읽힌다.
                _tracer.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f);
                _tracer.sharedMaterial = FlashMaterial();
                _tracer.enabled = false;
            }
        }

        // <b>재질은 Resources 에 둔다.</b> 런타임 Shader.Find 로 만들면 그 셰이더를 쓰는 재질이
        // 프로젝트에 하나도 없어 빌드에서 스트리핑에 날아간다 — 에디터에서만 보이는 이펙트가 된다.
        private static Material FlashMaterial()
        {
            if (_sharedFlashMaterial == null)
            {
                _sharedFlashMaterial = Resources.Load<Material>("Interaction/M_MuzzleFlash");
            }
            return _sharedFlashMaterial;
        }

    }
}
