using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 무기 설정값 — 원문이 고정한 것(수면 5초·행동 불가 3초·마취총 6발·테이저 3발)과
    // "설정값으로 분리"하라고 한 것(사거리·재사용 시간·근접 피해)을 한 자리에 둔다.
    // 근접 피해량은 원문에 수치가 없어 플레이테스트 전 임시값이다.
    public readonly struct WeaponSettings
    {
        // 366행: 경기 전체 6발. <b>2026-09-21 부터 도둑 수에 비례한다</b> — 명부가 서면
        // WeaponAmmoLedger.TranquilizerAmmoOverride 가 3×도둑수로 덮는다(사용자 확정 "3x 도둑수").
        // 이 값은 명부가 아직 없을 때(로비 연습장·단독 검증)의 기본값이다.
        public readonly int TranquilizerAmmo;
        // 388행은 3발이었다. <b>5발로 올린다</b>(사용자 확정 2026-09-21) — 도둑의 유일한 기본
        // 무기인데 집주인 체력이 도둑 수에 비례해 오르면서 3발로는 한 판에 한 번도 못 살린다.
        public readonly int TaserAmmo;
        public readonly float SleepSeconds;        // 367행: 정확히 5초
        public readonly float DisableSeconds;      // 385행: 정확히 3초
        public readonly float TranquilizerRange;   // 설정값
        public readonly float TaserRange;          // 설정값
        public readonly float RangedReuseSeconds;  // 설정값
        // 설정값 — 근접 사거리는 공격자 원점에서 상대 원점까지의 거리(다른 규칙의 유효 거리와 같은 잣대). 무기별이다 —
        // "총 사거리 2m 정도, 야구방망이는 더 길게"(사용자 확정 2026-09-07; 방망이 값은 임시). 눈→구 중심 이동 거리로 재던
        // 이전 값(2.0)은 실측상 몸 원점 3.25m까지 닿았다(눈 앞 0.25 + 두께 0.5 + 캡슐 0.5가 더해져서).
        public readonly float FryingPanReach;
        public readonly float BaseballBatReach;
        // 설정값 — 근접 조준의 두께(눈→시선 구 캐스트 반경, m). 부채꼴(좌우 합계 각)을 대체한다(조준층 통일
        // 2026-09-06 밤). "손맛"은 이 숫자로 맞춘다 — 다중 아바타 하네스에서 조정.
        public readonly float MeleeCastRadius;
        public readonly float FryingPanReuseSeconds;   // 설정값 — 가볍고 빠르다
        public readonly float BaseballBatReuseSeconds; // 설정값 — 무겁고 느리다(피해는 더 큼)
        public readonly float FryingPanDamage;     // 임시값
        public readonly float BaseballBatDamage;   // 임시값
        // 무기별로 나뉜다 — 프라이팬은 난타(짧은 재사용·작은 넉백), 야구방망이는 한 방(긴 재사용·큰 넉백)이다.
        // 방망이의 큰 넉백은 집주인이 도둑을 자기 함정 쪽으로 밀어내라고 준 것이다(사용자 확정 2026-09-09).
        // 수면·탑승 중엔 둘 다 0(372·169행).

        public readonly float FryingPanKnockbackMeters;

        public readonly float BaseballBatKnockbackMeters;



        public float KnockbackFor(EquipmentKind kind) =>

            kind == EquipmentKind.BaseballBat ? BaseballBatKnockbackMeters : FryingPanKnockbackMeters;

        public WeaponSettings(
            int tranquilizerAmmo, int taserAmmo, float sleepSeconds, float disableSeconds,
            float tranquilizerRange, float taserRange, float rangedReuseSeconds,
            float fryingPanReach, float baseballBatReach, float meleeCastRadius, float fryingPanReuseSeconds, float baseballBatReuseSeconds,
            float fryingPanDamage, float baseballBatDamage,
            float fryingPanKnockbackMeters, float baseballBatKnockbackMeters)
        {
            if (tranquilizerAmmo < 0) throw new ArgumentOutOfRangeException(nameof(tranquilizerAmmo));
            if (taserAmmo < 0) throw new ArgumentOutOfRangeException(nameof(taserAmmo));
            if (sleepSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(sleepSeconds));
            if (disableSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(disableSeconds));
            if (fryingPanReach <= 0f) throw new ArgumentOutOfRangeException(nameof(fryingPanReach));
            if (baseballBatReach <= 0f) throw new ArgumentOutOfRangeException(nameof(baseballBatReach));
            if (meleeCastRadius < 0f) throw new ArgumentOutOfRangeException(nameof(meleeCastRadius));
            TranquilizerAmmo = tranquilizerAmmo;
            TaserAmmo = taserAmmo;
            SleepSeconds = sleepSeconds;
            DisableSeconds = disableSeconds;
            TranquilizerRange = tranquilizerRange;
            TaserRange = taserRange;
            RangedReuseSeconds = rangedReuseSeconds;
            FryingPanReach = fryingPanReach;
            BaseballBatReach = baseballBatReach;
            MeleeCastRadius = meleeCastRadius;
            FryingPanReuseSeconds = fryingPanReuseSeconds;
            BaseballBatReuseSeconds = baseballBatReuseSeconds;
            FryingPanDamage = fryingPanDamage;
            BaseballBatDamage = baseballBatDamage;
            FryingPanKnockbackMeters = fryingPanKnockbackMeters;
            BaseballBatKnockbackMeters = baseballBatKnockbackMeters;
        }

        public static WeaponSettings Default => new WeaponSettings(
            tranquilizerAmmo: 6, taserAmmo: 5, sleepSeconds: 5f, disableSeconds: 3f,
            tranquilizerRange: 25f, taserRange: 15f, rangedReuseSeconds: 0.6f,
            fryingPanReach: 2.0f, baseballBatReach: 2.6f, meleeCastRadius: 0.5f, fryingPanReuseSeconds: 0.35f, baseballBatReuseSeconds: 1.2f,
            fryingPanDamage: 15f, baseballBatDamage: 35f,
            fryingPanKnockbackMeters: 1.0f, baseballBatKnockbackMeters: 3.0f);

        public int AmmoFor(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.TranquilizerGun: return TranquilizerAmmo;
                case EquipmentKind.TaserGun: return TaserAmmo;
                default: return 0;
            }
        }

        public float RangeFor(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.TranquilizerGun: return TranquilizerRange;
                case EquipmentKind.TaserGun: return TaserRange;
                case EquipmentKind.BaseballBat: return BaseballBatReach;
                default: return FryingPanReach;
            }
        }

        public float ReuseSecondsFor(EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.FryingPan: return FryingPanReuseSeconds;
                case EquipmentKind.BaseballBat: return BaseballBatReuseSeconds;
                default: return RangedReuseSeconds;
            }
        }
    }

    // 탄약 장부 — 무기 인스턴스(ItemId)마다 남은 발 수. "해당 무기 인스턴스는 경기 전체에서
    // 총 6발"이라 종류가 아니라 인스턴스에 붙는다. 처음 보는 인스턴스는 종류 기본값으로 시작한다
    // (기본 지급·맵 획득 모두 같은 값 — 맵 마취총의 탄 수는 원문에 없어 같은 값을 쓴다).
    // 재사용 시간도 여기서 센다(배우별 마지막 사용 시각).
    public sealed class WeaponAmmoLedger
    {
        private readonly Dictionary<int, int> _ammo = new Dictionary<int, int>();
        private readonly Dictionary<int, float> _lastUseSeconds = new Dictionary<int, float>();
        private readonly WeaponSettings _settings;

        /// <summary>
        /// <b>마취총 탄창을 도둑 수에 맞춰 덮어쓴다</b>(사용자 확정 2026-09-21 "3x 도둑수").
        /// 0 이면 설정값 그대로다 — 명부가 아직 없는 로비 연습장·단독 검증이 그 경우다.
        ///
        /// <para>
        /// 설정 struct 를 다시 만들지 않는 이유: 규칙과 장부가 같은 값을 <b>복사해</b> 들고 있어
        /// 한쪽만 바꾸면 조용히 갈라진다. 탄창은 명부가 선 뒤에 정해지는 유일한 값이므로
        /// 그것만 이 자리에서 덮는다. 명부는 경기 시작 때 한 번 서고 그 뒤로 바뀌지 않는다.
        /// </para>
        /// </summary>
        public int TranquilizerAmmoOverride { get; set; }

        public WeaponAmmoLedger(in WeaponSettings settings)
        {
            _settings = settings;
        }

        // 이 무기가 가득 찼을 때의 탄약. 마취총만 명부 기반 덮어쓰기를 본다.
        //
        // HUD 의 "잔탄/최대"에서 최대가 이 값이어야 한다 — 설정값(6)을 그대로 쓰면 1대1 은 3/6,
        // 1대4 는 12/6 으로 뜬다(사용자 지적 2026-09-22 "3/12가 맞지 않냐"). 잔탄과 최대는
        // 같은 장부에서 나와야 어긋나지 않는다.
        public int Capacity(EquipmentKind kind) => CapacityOf(kind);

        private int CapacityOf(EquipmentKind kind)
        {
            if (kind == EquipmentKind.TranquilizerGun && TranquilizerAmmoOverride > 0)
            {
                return TranquilizerAmmoOverride;
            }
            return _settings.AmmoFor(kind);
        }

        public int Remaining(in EquipmentItem weapon)
        {
            if (!WeaponUseRule.IsRanged(weapon.Kind))
            {
                return int.MaxValue;
            }
            if (!_ammo.TryGetValue(weapon.ItemId, out int remaining))
            {
                remaining = CapacityOf(weapon.Kind);
                _ammo[weapon.ItemId] = remaining;
            }
            return remaining;
        }

        // "Host가 유효한 발사 요청을 승인하여 투사체를 생성하는 순간 탄약을 1발 소모한다.
        //  이후 빗나가거나 환경 물체에 맞아도 탄약을 돌려주지 않는다."(392행)
        public bool TryConsume(in EquipmentItem weapon)
        {
            if (!WeaponUseRule.IsRanged(weapon.Kind))
            {
                return true;
            }
            int remaining = Remaining(in weapon);
            if (remaining <= 0)
            {
                return false;
            }
            _ammo[weapon.ItemId] = remaining - 1;
            return true;
        }

        public bool IsOnCooldown(int actorId, EquipmentKind kind, float now)
        {
            return _lastUseSeconds.TryGetValue(actorId, out float last)
                && now - last < _settings.ReuseSecondsFor(kind);
        }

        public void MarkUsed(int actorId, float now)
        {
            _lastUseSeconds[actorId] = now;
        }
    }
}
