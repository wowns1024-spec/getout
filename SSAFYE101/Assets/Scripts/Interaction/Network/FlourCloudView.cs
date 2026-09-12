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
        // 아직 안 터진 포대. 터지면 감춘다.
        [SerializeField] private GameObject _sack;

        // 집주인 화면에서의 불투명도 배수. 0에 가까울수록 면역이 강해지고, 1이면 도둑과 같다.
        [SerializeField, Range(0f, 1f)] private float _homeownerOpacity = 0.30f;
        // 집주인 화면에서의 발생량 배수. 알파 혼합에서는 겹치는 <b>장수</b>가 불투명도를
        // 만들기 때문에, 알갱이 알파만 낮추면 스무 장쯤 겹치는 순간 다시 막힌다 —
        // 실제로 투과시키려면 장수도 같이 줄여야 한다.
        [SerializeField, Range(0f, 1f)] private float _homeownerDensity = 0.14f;

        private NetworkPlacedTrapAuthority _trap;
        private InteractionLedgerContext _context;
        private int _seenTriggerCount;
        private float _cloudUntil = -1f;
        private float _cloudSeconds = 15f;
        private Color _cloudBaseColor = Color.white;
        private float _cloudBaseRate = 1f;

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (_context != null)
            {
                _cloudSeconds = _context.FlourCloudSeconds;
            }
            _seenTriggerCount = _trap.TriggerCount;

            if (_cloud != null)
            {
                _cloudBaseColor = _cloud.main.startColor.color;
                _cloudBaseRate = _cloud.emission.rateOverTime.constant;
                _cloud.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
                Burst();
            }
            if (_cloudUntil > 0f && Time.time >= _cloudUntil)
            {
                _cloudUntil = -1f;
                if (_cloud != null)
                {
                    // 이미 태어난 알갱이는 제 수명대로 흩어지게 둔다 — 갑자기 사라지면
                    // 걷히는 것이 아니라 꺼지는 것으로 보인다.
                    _cloud.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                SetSackVisible(true);
            }
        }

        private void Burst()
        {
            SetSackVisible(false);
            if (_burst != null)
            {
                _burst.Play(true);
            }
            if (_cloud != null)
            {
                _cloud.Play(true);
            }
            _cloudUntil = Time.time + _cloudSeconds;
        }

        private void SetSackVisible(bool visible)
        {
            if (_sack != null && _sack.activeSelf != visible)
            {
                _sack.SetActive(visible);
            }
        }

        // 이 피어의 역할로 구름 농도를 정한다. 판단 재료가 없으면 도둑 취급 —
        // 은닉 뷰와 같은 기준이다(안 보여야 할 것이 보이는 쪽이 진단하기 쉽다).
        //
        // 농도를 <b>머티리얼이 아니라 파티클 설정으로</b> 낮춘다. 피어마다 머티리얼을
        // 복제하지 않아도 되고 정리할 것도 없다.
        //
        // 두 값을 같이 내린다. 알파 혼합에서 최종 불투명도는 1 - (1 - a)^n 이라 <b>겹치는
        // 장수 n이 알파 a만큼 중요하다</b> — 알파만 0.12까지 내려도 스무 장이 겹치면 다시
        // 막혔다(실측). 장수를 줄여야 사이로 보인다.
        private void ApplyLocalOpacity()
        {
            if (_cloud == null || !LocalActorIsHomeowner())
            {
                return;
            }
            Color c = _cloudBaseColor;
            ParticleSystem.MainModule main = _cloud.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(c.r, c.g, c.b, c.a * _homeownerOpacity));
            ParticleSystem.EmissionModule emission = _cloud.emission;
            emission.rateOverTime = _cloudBaseRate * _homeownerDensity;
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
