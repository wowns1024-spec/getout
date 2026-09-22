using System;
using System.Text;

namespace GetOut.Interaction
{
    // 다이얼 추측 기록 한 줄을 정수 하나로 싣는다 — 복제([Networked] 배열)용.
    //
    // "추측 기록 UI 필수"(1단계)인데 기록은 Host 코어(SafeCrackingProgress.DialHistory)에만 있어 클라이언트가 볼 수
    // 없었다. 문자열 배열은 복제 비용이 크고 고정 길이 문자열은 자릿수·판정을 따로 실어야 해서, 한 줄을 long 하나로
    // 접는다: [숫자열을 정수로][자릿수 4비트][스트라이크 4비트][볼 4비트]. 자릿수를 함께 싣는 이유는 앞자리 0
    // ("0123")이 정수화에서 사라지기 때문이다. 자릿수는 풀(0~9) 크기 이하라 최대 10, 스트라이크·볼도 10 이하 — 4비트에 든다.
    public static class SafeDialHistoryCodec
    {
        private const int FieldBits = 4;
        private const long FieldMask = (1L << FieldBits) - 1;
        public const int MaxDigits = 10;

        public static long Pack(in SafeDialGuessRecord record) => Pack(record.Guess, record.Strikes, record.Balls);

        public static long Pack(string guess, int strikes, int balls)
        {
            if (guess == null)
            {
                throw new ArgumentNullException(nameof(guess));
            }
            if (guess.Length == 0 || guess.Length > MaxDigits)
            {
                throw new ArgumentException($"추측은 1~{MaxDigits}자리여야 한다.", nameof(guess));
            }
            if (strikes < 0 || strikes > FieldMask || balls < 0 || balls > FieldMask)
            {
                throw new ArgumentOutOfRangeException(nameof(strikes), "스트라이크·볼은 0~15 범위여야 한다.");
            }
            long digits = 0;
            for (int i = 0; i < guess.Length; i++)
            {
                int digit = guess[i] - '0';
                if (digit < 0 || digit > 9)
                {
                    throw new ArgumentException("추측은 숫자만 담아야 한다.", nameof(guess));
                }
                digits = digits * 10 + digit;
            }
            return (((digits << FieldBits) | (long)guess.Length) << FieldBits | (long)strikes) << FieldBits | (long)balls;
        }

        public static SafeDialGuessRecord Unpack(long packed)
        {
            int balls = (int)(packed & FieldMask);
            packed >>= FieldBits;
            int strikes = (int)(packed & FieldMask);
            packed >>= FieldBits;
            int length = (int)(packed & FieldMask);
            long digits = packed >> FieldBits;
            if (length <= 0 || length > MaxDigits)
            {
                throw new ArgumentException("복제된 기록의 자릿수가 깨졌다.", nameof(packed));
            }
            StringBuilder builder = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                builder.Insert(0, (char)('0' + (int)(digits % 10)));
                digits /= 10;
            }
            return new SafeDialGuessRecord(builder.ToString(), strikes, balls);
        }
    }

    // 3단계 연타의 간격 규칙 — 클라이언트가 RPC로 쏟아내는 탭을 Host가 받아 주는 최소 틱 간격.
    // "연타 누적"은 사람 손 속도(초당 5~10회)를 전제한 게이지라, 스크립트 스팸이 한 틱에 게이지를 채우는 것을 막는다.
    public static class SafeOpenTapRule
    {
        // lastTapTick < 0 = 아직 탭이 없었다. minIntervalTicks 0 이하는 1로 본다(틱당 1회).
        public static bool CanTap(int lastTapTick, int nowTick, int minIntervalTicks)
        {
            if (lastTapTick < 0)
            {
                return true;
            }
            return nowTick - lastTapTick >= Math.Max(1, minIntervalTicks);
        }
    }
}
