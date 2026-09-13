using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 밀가루 구름 표시 — 포대가 터지면 흰 구름이 서고, 수명이 다하면 걷힌다.
    //
    // 판정은 NetworkPlacedTrapAuthority가 하고 여기는 읽기만 한다(PunchMachineView·
    // FloorCollapseView와 같은 문법).
    //
    // <b>시야 차단의 실체가 이 구름이다.</b> 피해자에게 적용하는 수치가 아니다 — IDamageable에
    // 시야 축이 없고, 만들더라도 화면을 가리는 일은 결국 각 피어의 카메라 앞에서 일어난다.
    // 파티클이 충분히 두꺼우면 그 안에 선 도둑은 실제로 건너편을 못 본다. 바닥 붕괴가 낙하를
    // 수치가 아니라 월드 변경으로 처리한 것과 같은 형태다.
    //
    // <b>집주인은 자기 함정에 면역이다.</b> 구름은 전원에게 보이되(집주인도 어디가 막혔는지
    // 알아야 한다) 집주인 쪽에서는 옅게 그린다 — 진하게 그리면 자기가 깐 함정에 자기 시야가
    // 막혀 면역 규칙이 깨진다. 판정이 아니라 표시의 문제이므로 각 피어가 자기 역할로 정한다.
    //
    // 발동은 복제된 TriggerCount의 증가로 안다. IsRevealed는 한 방향 래치라 두 번째 발동을
    // 구분하지 못하는데, 이 함정은 구름이 걷힌 뒤 다시 터지므로 셀 수 있는 값이 필요하다.
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class FlourCloudView : NetworkBehaviour
    {
        // 터지는 순간의 일회성 연출(에셋 팩의 퍽). 비워두면 생략한다.
        [SerializeField] private ParticleSystem _burst;
        // 15초 동안 서 있는 구름 본체. 루프 이미터라 수명을 여기서 끊어 준다.
        [SerializeField] private ParticleSystem _cloud;
        // 바깥을 두르는 옅은 층. 본체만 있으면 덩어리 경계에서 농도가 뚝 끊겨 크기가
        // 커질수록 "붙여 놓은 덩어리"로 보인다. 같은 재료를 옅게·넓게 한 겹 더 깔아
        // 가장자리로 갈수록 사라지는 기울기를 만든다. 비워두면 본체만 쓴다.
        [SerializeField] private ParticleSystem _halo;
        // 아직 안 터진 포대. 터지면 감춘다.
        [SerializeField] private GameObject _sack;

        // 집주인 화면에서의 불투명도 배수. 0에 가까울수록 면역이 강해지고, 1이면 도둑과 같다.
        [SerializeField, Range(0f, 1f)] private float _homeownerOpacity = 0.22f;

        // 이보다 가까우면 떨어뜨리지 않고 그 자리에서 터뜨린다(천장이 낮은 자리).
        [SerializeField] private float _minFallMeters = 0.25f;

        private NetworkPlacedTrapAuthority _trap;
        private FlourFallColumn _column;
        private InteractionLedgerContext _context;
        private int _seenTriggerCount;
        private float _cloudUntil = -1f;
        private float _cloudSeconds = 15f;
        private Color _cloudBaseColor = Color.white;
        private Color _haloBaseColor = Color.white;

        // 매달려 있을 때의 자세. 재무장하면 여기로 되돌린다 — 떨어뜨린 자리에 그대로
        // 두면 두 번째 발동에서 자루가 공중에 떠 있다.
        private Vector3 _sackRestLocalPosition;
        private Quaternion _sackRestLocalRotation;
        private bool _falling;
        private float _fallSeconds;
        private float _fallStartedAt;
        private Vector3 _fallFrom;
        private Vector3 _fallTo;
        private Quaternion _fallSpin = Quaternion.identity;

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            _column = GetComponent<FlourFallColumn>();
            if (_sack != null)
            {
                _sackRestLocalPosition = _sack.transform.localPosition;
                _sackRestLocalRotation = _sack.transform.localRotation;
            }
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (_context != null)
            {
                _cloudSeconds = _context.FlourCloudSeconds;
            }
            _seenTriggerCount = _trap.TriggerCount;

            if (_cloud != null)
            {
                _cloudBaseColor = _cloud.main.startColor.color;
                _cloud.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (_halo != null)
            {
                _haloBaseColor = _halo.main.startColor.color;
                _halo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            ApplyLocalOpacity();
            SetSackVisible(true);

            // 늦게 합류한 피어가 이미 터진 함정을 만날 수 있다. 남은 수명을 정확히 알 수는
            // 없으므로(복제하지 않는다) 구름을 세우지 않고 포대만 감춘다 — 없어야 할 구름이
            // 서 있는 것보다 낫다. 다음 발동부터는 모두가 같은 것을 본다.
            if (_trap.IsRevealed)
            {
                SetSackVisible(false);
            }
        }

        public override void Render()
        {
            if (_trap == null)
            {
                return;
            }
            int count = _trap.TriggerCount;
            if (count != _seenTriggerCount)
            {
                _seenTriggerCount = count;
                // [실험] 발동·재매달림 시각을 경기 시계로 찍는다 — 재무장 15초 안에 자루가
                // 다시 생기는지 눈이 아니라 수치로 가린다(2026-09-13 사용자 지적).
                Debug.Log($"[밀가루] 발동 #{count} 경기 {MatchNow():F1}s — 자루는 {_cloudSeconds:F0}초 뒤 다시 매달린다");
                BeginFall();
            }
            if (_falling)
            {
                Fall();
            }
            if (_cloudUntil > 0f && MatchNow() >= _cloudUntil)
            {
                _cloudUntil = -1f;
                // 이미 태어난 알갱이는 제 수명대로 흩어지게 둔다 — 갑자기 사라지면
                // 걷히는 것이 아니라 꺼지는 것으로 보인다.
                if (_cloud != null)
                {
                    _cloud.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                if (_halo != null)
                {
                    _halo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                Debug.Log($"[밀가루] 자루 다시 매달림 — 경기 {MatchNow():F1}s");
                SetSackVisible(true);
            }
        }

        // 발동 — 자루가 떨어지기 시작한다.
        //
        // <b>떨어지는 장면이 이 함정의 정체다.</b> 판정은 아래를 지나는 순간 호스트에서
        // 이미 끝났고(피해·돈보따리), 여기서 하는 일은 왜 천장에 매달았는지를 보여 주는
        // 것뿐이다. 자루를 그 자리에서 지우면 천장에서 퍽 소리만 나고 저 아래에 구름이
        // 생겨, 실측 평균 층고 3.79m에서는 3m가 통째로 빈다.
        //
        // 낙하는 복제하지 않는다 — 시작 자리와 도착 자리가 모든 피어에서 같고(씬 형상이
        // 같다) 결과에 영향을 주지 않는 연출이다. FallColumn이 길이를 스스로 재는 것과
        // 같은 문법이다.
        private void BeginFall()
        {
            if (_sack == null || _column == null)
            {
                Impact();
                return;
            }
            SetSackVisible(true);
            _fallFrom = _sack.transform.position;
            _fallTo = _column.ImpactPoint;
            // 낙하 시간은 기둥이 잰 값을 그대로 쓴다 — 여기서 따로 구하면 연출과 판정이
            // 다른 순간을 가리키고, 자루가 닿기 전에 피해가 들어가거나 그 반대가 된다.
            _fallSeconds = _column.FallSeconds;
            if (Vector3.Distance(_fallFrom, _fallTo) < _minFallMeters || _fallSeconds <= 0f)
            {
                Impact();
                return;
            }
            // 떨어지면서 조금 넘어간다. 축을 자루의 긴 쪽에 걸어 뒤집히지 않게 한다.
            _fallSpin = Quaternion.AngleAxis(38f, _sack.transform.right);
            _falling = true;
            _fallStartedAt = Time.time;
        }

        private void Fall()
        {
            float k = (Time.time - _fallStartedAt) / _fallSeconds;
            if (k >= 1f)
            {
                Impact();
                return;
            }
            // 등속이 아니라 가속 — 매달려 있다가 끊어진 것으로 보여야 한다.
            _sack.transform.position = Vector3.LerpUnclamped(_fallFrom, _fallTo, k * k);
            _sack.transform.localRotation = Quaternion.SlerpUnclamped(
                _sackRestLocalRotation, _sackRestLocalRotation * _fallSpin, k);
        }

        private void Impact()
        {
            _falling = false;
            if (_burst != null && _column != null)
            {
                // 퍽은 부딪힌 자리에서 난다. 천장에 고정해 두면 자루는 아래에서 터지는데
                // 연출만 위에 남는다.
                _burst.transform.position = _column.ImpactPoint;
            }
            SetSackVisible(false);
            if (_burst != null)
            {
                _burst.Play(true);
            }
            if (_cloud != null)
            {
                _cloud.Play(true);
            }
            if (_halo != null)
            {
                _halo.Play(true);
            }
            // <b>재무장과 같은 시계를 쓴다.</b> 구름이 걷히는 순간이 곧 재무장이 끝나는
            // 순간이라(정의의 RearmSeconds = FlourCloudSeconds) 둘이 다른 시계를 보면
            // "자루는 다시 매달렸는데 아직 안 터진다" 또는 그 반대가 생긴다. 경기 시계는
            // 틱에서 나오고 Time.time 은 실시간이라 평소엔 같이 흐르지만, 시계를 보정하거나
            // 점프시키는 순간(검증·재접속) 갈라진다 — 실측 2026-09-13, 9.3초 차이.
            _cloudUntil = MatchNow() + _cloudSeconds;
        }

        // 판정이 쓰는 시계. 컨텍스트가 없으면(단독 검증 씬) 실시간으로 물러난다.
        private float MatchNow()
        {
            return _context != null ? _context.MatchElapsedSeconds : Time.time;
        }

        private void SetSackVisible(bool visible)
        {
            if (_sack == null)
            {
                return;
            }
            if (visible && !_falling)
            {
                // 다시 매달린다 — 떨어뜨린 자리에 그대로 두면 두 번째 발동에서 자루가
                // 공중에서 다시 떨어진다.
                _sack.transform.localPosition = _sackRestLocalPosition;
                _sack.transform.localRotation = _sackRestLocalRotation;
            }
            if (_sack.activeSelf != visible)
            {
                _sack.SetActive(visible);
            }
        }

        // 이 피어의 역할로 구름 농도를 정한다. 판단 재료가 없으면 도둑 취급 —
        // 은닉 뷰와 같은 기준이다(안 보여야 할 것이 보이는 쪽이 진단하기 쉽다).
        //
        // 농도를 <b>머티리얼이 아니라 파티클 시작 색으로</b> 낮춘다. 구름 머티리얼이 가산
        // 혼합이라 알파만 줄이면 알갱이가 겹치는 순간 다시 흰색으로 포화한다 — 실제로 옅게
        // 하려면 더해지는 밝기 자체를 낮춰야 한다. 덤으로 피어마다 머티리얼을 복제할 필요가
        // 없어져 정리할 것도 사라진다.
        private void ApplyLocalOpacity()
        {
            if (!LocalActorIsHomeowner())
            {
                return;
            }
            // 두 층에 같은 배수를 건다 — 안팎의 기울기는 그대로 두고 전체만 옅어진다.
            Dim(_cloud, _cloudBaseColor);
            Dim(_halo, _haloBaseColor);
        }

        private void Dim(ParticleSystem system, Color baseColor)
        {
            if (system == null)
            {
                return;
            }
            ParticleSystem.MainModule main = system.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(
                baseColor.r * _homeownerOpacity,
                baseColor.g * _homeownerOpacity,
                baseColor.b * _homeownerOpacity,
                baseColor.a * _homeownerOpacity));
        }

        private bool LocalActorIsHomeowner()
        {
            if (_context == null || Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                return false;
            }
            return _context.TryGetRole(ActorIds.From(Runner.LocalPlayer), out PlayerRole role)
                && role == PlayerRole.Homeowner;
        }

    }
}
