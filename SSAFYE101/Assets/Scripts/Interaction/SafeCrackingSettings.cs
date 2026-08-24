using System;

namespace GetOut.Interaction
{
    // 금고 미니게임 설정 값 (기획서 6-2·10절). 하드코딩 대신 설정 객체로 분리 (GIT_RULES).
    // 2단계 존 폭·바 속도는 조작(뷰) 쪽 값이라 여기 없다 — 코어는 시도의 성공/미스 결과만 받는다.
    public readonly struct SafeCrackingSettings
    {
        public readonly int DialDigitCount;     // 자릿수 = 사고 부하 다이얼. 확정 4
        public readonly int DialPoolMin;        // 풀 크기 = 미스(삑) 수 다이얼. 확정 1~9
        public readonly int DialPoolMax;
        public readonly int DialMissesPerBeep;  // 1단계 소음 티커: 누적 미스 N회마다 삑. 확정 3
        public readonly int LockRequiredStreak; // 2단계 연속 성공 요구. 확정 4 (미스 시 1연속부터)
        public readonly float OpenGaugeAmount;  // 3단계 연타 게이지량(소요 초 환산). 임시 8~12

        public SafeCrackingSettings(
            int dialDigitCount,
            int dialPoolMin,
            int dialPoolMax,
            int dialMissesPerBeep,
            int lockRequiredStreak,
            float openGaugeAmount)
        {
            if (dialPoolMin < 0 || dialPoolMax > 9 || dialPoolMin > dialPoolMax)
            {
                throw new ArgumentOutOfRangeException(nameof(dialPoolMin), "숫자 풀은 0~9 범위의 유효 구간이어야 한다.");
            }
            int poolSize = dialPoolMax - dialPoolMin + 1;
            // 중복 없는 코드라 자릿수가 풀보다 크면 정답 자체가 만들어질 수 없다
            if (dialDigitCount <= 0 || dialDigitCount > poolSize)
            {
                throw new ArgumentOutOfRangeException(nameof(dialDigitCount), "자릿수는 1 이상, 풀 크기 이하여야 한다.");
            }
            if (dialMissesPerBeep <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dialMissesPerBeep), "삑 주기는 0보다 커야 한다.");
            }
            if (lockRequiredStreak <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lockRequiredStreak), "연속 성공 요구는 0보다 커야 한다.");
            }
            if (openGaugeAmount <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(openGaugeAmount), "개방 게이지량은 0보다 커야 한다.");
            }

            DialDigitCount = dialDigitCount;
            DialPoolMin = dialPoolMin;
            DialPoolMax = dialPoolMax;
            DialMissesPerBeep = dialMissesPerBeep;
            LockRequiredStreak = lockRequiredStreak;
            OpenGaugeAmount = openGaugeAmount;
        }
    }
}
