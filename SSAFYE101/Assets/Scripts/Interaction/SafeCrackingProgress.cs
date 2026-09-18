using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 금고 3단계 진행도 상태 머신 (오프라인 코어).
    // 조작 예약·취소·교대는 홀드 엔진(IHoldAuthority)이, 판정 확정은 추후 Host가 맡고,
    // 여기는 "진행도가 어떻게 쌓이고 무엇이 유지되는가"만 담는다.
    //
    // 진행도 이원화:
    //  - 단계 지속 상태(도둑팀 공유 유지): 현재 단계, 다이얼 정답·추측 기록·누적 미스
    //  - 조작 일시 상태(취소·교대 시 초기화): 연속 성공 카운트, 개방 게이지 → ResetTransientState()
    public sealed class SafeCrackingProgress
    {
        private readonly SafeCrackingSettings _settings;
        private readonly string _secret;
        private readonly List<SafeDialGuessRecord> _dialHistory = new List<SafeDialGuessRecord>();

        public SafeStage Stage { get; private set; } = SafeStage.Dial;
        public bool IsOpened => Stage == SafeStage.Opened;

        // 1단계 지속 상태 — "추측 기록 UI 필수", 교대 릴레이의 원천
        public IReadOnlyList<SafeDialGuessRecord> DialHistory => _dialHistory;
        public int DialMissCount { get; private set; }

        // 조작 일시 상태
        public int LockStreak { get; private set; }
        public float OpenGauge { get; private set; }
        public float OpenProgress01 => Math.Min(1f, OpenGauge / _settings.OpenGaugeAmount);

        public SafeCrackingProgress(SafeCrackingSettings settings, string secret)
        {
            ValidateSettings(settings);
            ValidateCode(settings, secret, nameof(secret));
            _settings = settings;
            _secret = secret;
        }

        // Host가 판 시작 시 정답을 뽑는다. 리롤 없음 — 한 문제가 판 끝까지 지속된다.
        public static string CreateSecret(SafeCrackingSettings settings, Random random)
        {
            ValidateSettings(settings);
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            var pool = new List<char>();
            for (int d = settings.DialPoolMin; d <= settings.DialPoolMax; d++)
            {
                pool.Add((char)('0' + d));
            }
            var code = new char[settings.DialDigitCount];
            for (int i = 0; i < code.Length; i++)
            {
                int pick = random.Next(pool.Count);
                code[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            return new string(code);
        }

        // 1단계: 숫자야구 추측 제출. 정답이면 다음 단계로, 미스면 누적 후
        // "누적 미스 N회마다 삑" (확정 3회마다 — 90%가 정확히 1삑, 착수 신호).
        public SafeDialResult SubmitDialGuess(string guess)
        {
            RequireStage(SafeStage.Dial);
            ValidateCode(_settings, guess, nameof(guess));

            int strikes = 0;
            int balls = 0;
            // 개수만이 아니라 <b>어느 자리</b>가 맞았는지도 모은다(UI 요청 2026-09-18 — 자리마다
            // 스트라이크는 초록, 볼은 연노랑). UI 가 스스로 알아낼 수 없는 값이다: 정답은 비공개다.
            //
            // ⚠️ 정답이 새지 않는다 — 실리는 것은 「몇 번째 자리가 맞았나」이지 그 자리의 숫자가
            // 아니다. 그 숫자는 추측한 본인이 이미 아는 값이다.
            int strikeMask = 0;
            int ballMask = 0;
            for (int i = 0; i < guess.Length; i++)
            {
                if (guess[i] == _secret[i])
                {
                    strikes++;
                    strikeMask |= 1 << i;
                }
                else if (_secret.IndexOf(guess[i]) >= 0)
                {
                    balls++;
                    ballMask |= 1 << i;
                }
            }

            bool solved = strikes == _settings.DialDigitCount;
            bool beep = false;
            if (!solved)
            {
                DialMissCount++;
                beep = DialMissCount % _settings.DialMissesPerBeep == 0;
            }
            _dialHistory.Add(new SafeDialGuessRecord(guess, strikes, balls, strikeMask, ballMask));
            if (solved)
            {
                Stage = SafeStage.Lock;
            }
            return new SafeDialResult(strikes, balls, solved, beep);
        }

        // 2단계: 타이밍 시도 결과 반영. 미스는 매회 삑 + 1연속부터 다시.
        // 존 판정(hit 여부)은 조작 쪽 몫이고 코어는 연속 카운트만 관리한다.
        public SafeLockResult ApplyLockAttempt(bool hit)
        {
            RequireStage(SafeStage.Lock);

            if (!hit)
            {
                LockStreak = 0;
                return new SafeLockResult(0, unlocked: false, beepEmitted: true);
            }
            LockStreak++;
            bool unlocked = LockStreak >= _settings.LockRequiredStreak;
            if (unlocked)
            {
                Stage = SafeStage.Open;
                LockStreak = 0;
            }
            return new SafeLockResult(unlocked ? _settings.LockRequiredStreak : LockStreak, unlocked, beepEmitted: false);
        }

        // 3단계: 연타 누적. 실수 없는 게임이라 삑 없음, 게이지가 차면 개방 확정.
        // 음수만 거부한다 — 게이지를 되돌리는 유일한 경로는 ResetTransientState여야 하기 때문.
        // 0은 "아무 일도 없었음"(deltaTime 0 프레임 등)이라 no-op으로 통과시킨다.
        public SafeOpenResult AddOpenProgress(float amount)
        {
            RequireStage(SafeStage.Open);
            if (amount < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "연타 누적량은 음수일 수 없다.");
            }
            if (amount == 0f)
            {
                return new SafeOpenResult(OpenProgress01, opened: false);
            }

            OpenGauge += amount;
            if (OpenGauge >= _settings.OpenGaugeAmount)
            {
                Stage = SafeStage.Opened;
                return new SafeOpenResult(1f, opened: true);
            }
            return new SafeOpenResult(OpenProgress01, opened: false);
        }

        // 빠루: 임의 단계 하나를 생략. 단계가 순차라 "임의" = 현재 단계이고,
        // 완료·생략된 단계는 자연히 다시 올 수 없다. 소모·사용음("쾅") 처리는 호출부 책임.
        public void SkipCurrentStage()
        {
            switch (Stage)
            {
                case SafeStage.Dial:
                    Stage = SafeStage.Lock;
                    break;
                case SafeStage.Lock:
                    LockStreak = 0;
                    Stage = SafeStage.Open;
                    break;
                case SafeStage.Open:
                    OpenGauge = _settings.OpenGaugeAmount;
                    Stage = SafeStage.Opened;
                    break;
                default:
                    throw new InvalidOperationException("이미 열린 금고는 생략할 단계가 없다.");
            }
        }

        // 취소·중단·교대 시 호출 (무음 — 실패음은 미니게임 내 실수에만). 조작 일시 상태만
        // 초기화하고 다이얼 문제·기록·누적 미스는 도둑팀 공유로 유지한다.
        public void ResetTransientState()
        {
            LockStreak = 0;
            OpenGauge = 0f;
        }

        // struct는 default 생성을 막을 수 없어 생성자 검증이 우회된다 (예: default면
        // 빈 문자열이 즉시 정답, 게이지 0으로 나눠 NaN). 정상 생성된 설정은 자릿수 > 0이
        // 보장되므로 이 한 가지로 default를 잡아낸다.
        private static void ValidateSettings(in SafeCrackingSettings settings)
        {
            if (settings.DialDigitCount <= 0)
            {
                throw new ArgumentException("초기화되지 않은 설정(default)이다. 생성자로 만든 설정을 넘겨야 한다.", nameof(settings));
            }
        }

        private void RequireStage(SafeStage expected)
        {
            if (Stage != expected)
            {
                throw new InvalidOperationException($"현재 단계({Stage})에서는 {expected} 단계 조작을 할 수 없다.");
            }
        }

        // 정답·추측 공통 형식 검증: 자릿수 일치, 풀 범위 내 숫자, 중복 없음. 판정은 ClassifyCode 한 곳이고, 던지는 판
        // (ValidateCode — 코어 호출자의 순서·형식 위반)과 던지지 않는 판(IsValidCode — 클라이언트 RPC 입구가 나쁜 입력을
        // 조용히 버릴 때)이 같은 판정을 쓴다.
        private enum CodeFault { None, Null, Length, Range, Duplicate }

        public static bool IsValidCode(in SafeCrackingSettings settings, string code) =>
            ClassifyCode(in settings, code) == CodeFault.None;

        private static CodeFault ClassifyCode(in SafeCrackingSettings settings, string code)
        {
            if (code == null)
            {
                return CodeFault.Null;
            }
            if (code.Length != settings.DialDigitCount)
            {
                return CodeFault.Length;
            }
            for (int i = 0; i < code.Length; i++)
            {
                int digit = code[i] - '0';
                if (digit < settings.DialPoolMin || digit > settings.DialPoolMax)
                {
                    return CodeFault.Range;
                }
                if (code.IndexOf(code[i]) != i)
                {
                    return CodeFault.Duplicate;
                }
            }
            return CodeFault.None;
        }

        private static void ValidateCode(in SafeCrackingSettings settings, string code, string paramName)
        {
            switch (ClassifyCode(in settings, code))
            {
                case CodeFault.Null:
                    throw new ArgumentNullException(paramName);
                case CodeFault.Length:
                    throw new ArgumentException($"코드는 {settings.DialDigitCount}자리여야 한다.", paramName);
                case CodeFault.Range:
                    throw new ArgumentException($"코드 숫자는 {settings.DialPoolMin}~{settings.DialPoolMax} 범위여야 한다.", paramName);
                case CodeFault.Duplicate:
                    throw new ArgumentException("코드 숫자는 중복될 수 없다.", paramName);
            }
        }
    }
}
