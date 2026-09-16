using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 2단계 자물쇠 — 스타포스형 타이밍 바. 바는 Host 틱에 묶인 삼각파(0 → 1 → 0이 한 주기)라 어느 피어든 같은 틱에
    // 같은 위치를 계산한다. 존은 [center - half, center + half]이고 존 중심은 시도마다 Host가 새로 뽑는다.
    //
    // 판정은 Host가 한다(사용자 확정 2026-09-07 — 클라이언트가 hit만 보내면 2단계를 통과할 수 있었다). 클라이언트는
    // "눌렀다"를 Fusion 입력 비트(스페이스바 = Jump)로 보내고, 그 입력은 틱에 찍혀 도착하므로 Host는 그 틱의 바 위치로
    // 판정한다 — RPC 도착 시각으로 재는 것보다 정확하고 지연 보정이 필요 없다. 허용 오차(틱)는 사람 손의 흔들림 몫이다.
    //
    // <b>반폭은 연속 성공 수에 따라 좁아진다</b>(사용자 확정 2026-09-15). 고정 폭일 때는 관문이 아니었다 — 침착한
    // 플레이어(타이밍 오차 σ≈30ms)의 회당 성공률이 99.9%라 연속 4회를 평균 4.0시도로 끝냈다. 곡선을 둬서 마지막
    // 한 번에 긴장을 몰아넣는다(첫 회는 오히려 넓히고 뒤를 좁힌다).
    //
    // <para>
    // <b>허용 오차가 난이도의 하한이다.</b> 판정이 누른 틱 앞뒤를 훑으므로 반폭을 0으로 만들어도 오차 폭만큼은
    // 성공한다 — ±2틱(±31ms)이면 σ30ms 기준 70%다. 그래서 반폭만 줄이면 곡선이 먹지 않는다. 폭을 좁힐 때는
    // 허용 오차도 같이 봐야 한다(설정값, 지금은 1틱).
    // </para>
    public readonly struct SafeLockBarSettings
    {
        // 반폭 상한. 존 중심을 [2h, 1 - 2h]에서 뽑아 반환점을 배제하는데(<see cref="SafeLockBar.RandomZoneCenter"/>),
        // h가 이 값 이상이면 그 구간이 비어 배제 자체가 성립하지 않는다.
        public const float MaxZoneHalfWidth01 = 0.25f;

        public readonly float PeriodSeconds;      // 바가 0 → 1 → 0을 한 번 도는 시간
        public readonly int PressToleranceTicks;  // 누른 틱 앞뒤로 이만큼 안에 존이 있으면 성공

        // 연속 성공 수별 반폭(바 길이 1 기준). 인덱스 = 이번 시도 직전까지의 연속 성공 수.
        // 곡선보다 연속이 길어지면 마지막 값을 계속 쓴다 — 연속 요구(LockRequiredStreak)가 곡선보다 길게
        // 설정돼도 판정이 멎지 않게. 복제는 값 하나(이번 시도의 반폭)만 나가므로 이 배열은 Host 안에만 산다.
        private readonly float[] _zoneHalfWidths01;

        public SafeLockBarSettings(float periodSeconds, float zoneHalfWidth01, int pressToleranceTicks)
            : this(periodSeconds, new[] { zoneHalfWidth01 }, pressToleranceTicks)
        {
        }

        public SafeLockBarSettings(float periodSeconds, IReadOnlyList<float> zoneHalfWidths01, int pressToleranceTicks)
        {
            if (periodSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(periodSeconds), "바 주기는 0보다 커야 한다.");
            }
            if (zoneHalfWidths01 == null || zoneHalfWidths01.Count == 0)
            {
                throw new ArgumentException("반폭 곡선은 최소 한 칸이어야 한다.", nameof(zoneHalfWidths01));
            }
            if (pressToleranceTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pressToleranceTicks), "허용 오차는 음수일 수 없다.");
            }

            float[] widths = new float[zoneHalfWidths01.Count];
            for (int i = 0; i < widths.Length; i++)
            {
                float half = zoneHalfWidths01[i];
                if (half <= 0f || half >= MaxZoneHalfWidth01)
                {
                    throw new ArgumentOutOfRangeException(nameof(zoneHalfWidths01),
                        "존 반폭은 0과 " + MaxZoneHalfWidth01 + " 사이여야 한다 — 반환점 배제가 성립해야 하기 때문이다.");
                }
                widths[i] = half;
            }

            PeriodSeconds = periodSeconds;
            PressToleranceTicks = pressToleranceTicks;
            _zoneHalfWidths01 = widths;
        }

        // 곡선 칸 수. 설정을 눈으로 확인하는 자리(로그·검증)에서 쓴다.
        public int ZoneHalfWidthCount => _zoneHalfWidths01 != null ? _zoneHalfWidths01.Length : 0;

        // 이번 시도의 반폭. streak = 직전까지의 연속 성공 수.
        public float ZoneHalfWidthAt(int streak)
        {
            if (_zoneHalfWidths01 == null || _zoneHalfWidths01.Length == 0)
            {
                // default(SafeLockBarSettings)로 만들어진 값이다 — 조용히 0을 돌려주면 존이 사라진 채로 돈다.
                throw new InvalidOperationException("생성자를 거치지 않은 바 설정이다 — 반폭 곡선이 비어 있다.");
            }
            if (streak < 0)
            {
                streak = 0;
            }
            return streak >= _zoneHalfWidths01.Length
                ? _zoneHalfWidths01[_zoneHalfWidths01.Length - 1]
                : _zoneHalfWidths01[streak];
        }
    }

    public static class SafeLockBar
    {
        // 틱 tick에서의 바 위치(0~1). startTick 이전은 0(아직 출발 전).
        public static float Position01(int tick, int startTick, int tickRate, float periodSeconds)
        {
            if (tickRate <= 0 || periodSeconds <= 0f || tick <= startTick)
            {
                return 0f;
            }
            double elapsed = (tick - startTick) / (double)tickRate;
            double phase = elapsed / periodSeconds;
            phase -= Math.Floor(phase);
            double position = phase < 0.5 ? phase * 2.0 : 2.0 - phase * 2.0;
            return (float)position;
        }

        // 경계 포함. 부동소수 오차(0.5 - 0.42가 0.08보다 미세하게 크다)로 경계에서 실수가 나지 않게 아주 작은 여유를 둔다.
        private const float EdgeEpsilon = 1e-5f;

        public static bool IsInZone(float position01, float zoneCenter01, float zoneHalfWidth01) =>
            Math.Abs(position01 - zoneCenter01) <= zoneHalfWidth01 + EdgeEpsilon;

        // 누른 틱(입력이 찍힌 틱) 기준 판정 — 앞뒤 허용 오차 안의 어느 틱이든 존 안이면 성공.
        //
        // <b>반폭을 설정에서 꺼내지 않고 인자로 받는 이유</b>: 시도마다 값이 달라지므로, 판정은 반드시 그 시도에
        // <b>복제돼 나간(= UI가 그린)</b> 값 하나를 써야 한다. 여기서 연속 수로 다시 조회하면 Host의 연속 카운트가
        // 한 틱이라도 앞서 있을 때 화면과 판정이 다른 폭을 보게 된다.
        public static bool Judge(int pressTick, int startTick, int tickRate, in SafeLockBarSettings settings,
            float zoneCenter01, float zoneHalfWidth01)
        {
            for (int tick = pressTick - settings.PressToleranceTicks; tick <= pressTick + settings.PressToleranceTicks; tick++)
            {
                if (IsInZone(Position01(tick, startTick, tickRate, settings.PeriodSeconds), zoneCenter01, zoneHalfWidth01))
                {
                    return true;
                }
            }
            return false;
        }

        // 존 중심을 뽑는다 — [2h, 1 - 2h].
        //
        // <b>반환점(0·1) 근처를 배제한다.</b> 바는 왕복하므로 존이 끝에 가까우면 올라갈 때와 내려올 때의 창 두 개가
        // 붙어 사실상 한 번에 두 배가 된다 — 존이 끝에 닿으면 정확히 두 배다. 폭을 좁혀 난이도를 만드는 설계에서
        // 이 자리는 "운 좋으면 공짜"가 되어 곡선을 무의미하게 만든다(반폭 0.08 기준 추첨 범위의 약 절반이 영향권이었다).
        // 그래서 존 전체가 반환점에서 자기 폭만큼 떨어지도록 [h, 1-h]가 아니라 [2h, 1-2h]에서 뽑는다.
        public static float RandomZoneCenter(Random random, float zoneHalfWidth01)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            float min = 2f * zoneHalfWidth01;
            float max = 1f - 2f * zoneHalfWidth01;
            if (min >= max)
            {
                // 반폭이 0.25 이상이면 배제할 자리가 없다. 조용히 중앙으로 돌려보내면 모든 시도의 존이 같은 자리에
                // 뜨는데 그게 설정 실수라는 것을 아무도 모른다.
                throw new ArgumentOutOfRangeException(nameof(zoneHalfWidth01),
                    "반폭이 " + SafeLockBarSettings.MaxZoneHalfWidth01 + " 이상이면 반환점을 배제할 구간이 없다.");
            }
            return min + (float)random.NextDouble() * (max - min);
        }
    }
}
