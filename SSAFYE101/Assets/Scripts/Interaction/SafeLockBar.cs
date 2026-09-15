using System;

namespace GetOut.Interaction
{
    // 2단계 자물쇠 — 스타포스형 타이밍 바. 바는 Host 틱에 묶인 삼각파(0 → 1 → 0이 한 주기)라 어느 피어든 같은 틱에
    // 같은 위치를 계산한다. 존은 [center - half, center + half]이고 존 중심은 시도마다 Host가 새로 뽑는다.
    //
    // 판정은 Host가 한다(사용자 확정 2026-09-07 — 클라이언트가 hit만 보내면 2단계를 통과할 수 있었다). 클라이언트는
    // "눌렀다"를 Fusion 입력 비트(스페이스바 = Jump)로 보내고, 그 입력은 틱에 찍혀 도착하므로 Host는 그 틱의 바 위치로
    // 판정한다 — RPC 도착 시각으로 재는 것보다 정확하고 지연 보정이 필요 없다. 허용 오차(틱)는 사람 손의 흔들림 몫이다.
    public readonly struct SafeLockBarSettings
    {
        public readonly float PeriodSeconds;      // 바가 0 → 1 → 0을 한 번 도는 시간
        public readonly float ZoneHalfWidth01;    // 존 반폭(바 길이 1 기준)
        public readonly int PressToleranceTicks;  // 누른 틱 앞뒤로 이만큼 안에 존이 있으면 성공

        public SafeLockBarSettings(float periodSeconds, float zoneHalfWidth01, int pressToleranceTicks)
        {
            if (periodSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(periodSeconds), "바 주기는 0보다 커야 한다.");
            }
            if (zoneHalfWidth01 <= 0f || zoneHalfWidth01 >= 0.5f)
            {
                throw new ArgumentOutOfRangeException(nameof(zoneHalfWidth01), "존 반폭은 0과 0.5 사이여야 한다.");
            }
            if (pressToleranceTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pressToleranceTicks), "허용 오차는 음수일 수 없다.");
            }
            PeriodSeconds = periodSeconds;
            ZoneHalfWidth01 = zoneHalfWidth01;
            PressToleranceTicks = pressToleranceTicks;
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
        public static bool Judge(int pressTick, int startTick, int tickRate, in SafeLockBarSettings settings, float zoneCenter01)
        {
            for (int tick = pressTick - settings.PressToleranceTicks; tick <= pressTick + settings.PressToleranceTicks; tick++)
            {
                if (IsInZone(Position01(tick, startTick, tickRate, settings.PeriodSeconds), zoneCenter01, settings.ZoneHalfWidth01))
                {
                    return true;
                }
            }
            return false;
        }

        // 존이 바 밖으로 나가지 않는 범위에서 중심을 뽑는다 — [half, 1 - half].
        public static float RandomZoneCenter(Random random, float zoneHalfWidth01)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            return zoneHalfWidth01 + (float)random.NextDouble() * (1f - 2f * zoneHalfWidth01);
        }
    }
}
