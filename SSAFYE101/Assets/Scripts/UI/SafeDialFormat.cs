using System;
using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 1단계 다이얼의 입력 형식 — 자릿수와 숫자 풀. <b>S435 로 피드에 실려 온다.</b>
    ///
    /// <para>
    /// <b>왜 값을 나르는 그릇을 따로 두나.</b> 이 셋은 경기마다 공급자가 정하는 값이라
    /// 상수로 둘 수 없다. 그렇다고 세 정수를 따로 들고 다니면 <b>자릿수만 갱신되고 풀은
    /// 옛 값인</b> 어긋난 조합이 생긴다 — 그 조합으로 거른 제출은 Host 가 통지 없이 버려서
    /// 화면에는 「제출했는데 아무 반응이 없음」으로만 나타난다. 셋을 한 값으로 묶어 둔다.
    /// </para>
    ///
    /// <para>
    /// <b>제출 문자열이 한 글자당 한 숫자다</b>(<c>RequestSafeDialGuess(scene, string)</c>).
    /// 그래서 풀은 0~9 안에 있어야 표현된다. 그 밖의 값이 오면 이 형식으로는 보낼 수 없으므로
    /// <see cref="Fallback"/> 로 물러난다 — 표현할 수 없는 값을 표현한 척하지 않는다.
    /// 풀이 실제로 9 를 넘게 되면 문자열 규약부터 공급자와 다시 정해야 한다.
    /// </para>
    /// </summary>
    public readonly struct SafeDialFormat : IEquatable<SafeDialFormat>
    {
        /// 한 번에 제출하는 자리 수.
        public readonly int DigitCount;

        /// 허용 숫자의 하한(닫힌 구간).
        public readonly int DigitMin;

        /// 허용 숫자의 상한(닫힌 구간).
        public readonly int DigitMax;

        public SafeDialFormat(int digitCount, int digitMin, int digitMax)
        {
            DigitCount = digitCount;
            DigitMin = digitMin;
            DigitMax = digitMax;
        }

        /// <summary>
        /// 피드가 값을 아직 안 실었을 때 쓰는 값. <b>추정이 아니라 마지막 수단이다</b> —
        /// 출처는 <see cref="SafeDialRules"/> 에 적어 뒀다.
        /// </summary>
        public static SafeDialFormat Fallback => new SafeDialFormat(
            SafeDialRules.FallbackDigitCount, SafeDialRules.FallbackDigitMin, SafeDialRules.FallbackDigitMax);

        /// 풀에 든 숫자 개수.
        public int PoolSize => DigitMax - DigitMin + 1;

        /// <summary>
        /// 피드에서 읽는다. <b><c>0</c> 은 「발행되지 않았다」</b>(옛 12인자 생성자·<c>Hidden</c>)이며,
        /// 그 경우와 표현할 수 없는 범위에서는 <see cref="Fallback"/> 을 쓴다.
        /// </summary>
        public static SafeDialFormat From(in SafeMinigameState state)
        {
            var next = new SafeDialFormat(state.DialDigitCount, state.DialPoolMin, state.DialPoolMax);
            return next.IsUsable ? next : Fallback;
        }

        /// <summary>
        /// 이 형식으로 실제 제출을 만들 수 있는가.
        ///
        /// <para>
        /// 자릿수가 풀 크기보다 크면 <b>중복 없는 제출 자체가 불가능하다</b> — 그런 형식은
        /// 키패드를 그려 봐야 사용자가 영영 제출 버튼을 못 누른다.
        /// </para>
        /// </summary>
        public bool IsUsable =>
            DigitCount > 0 && DigitMin >= 0 && DigitMax <= 9 && DigitMin <= DigitMax && DigitCount <= PoolSize;

        /// <summary>이 숫자를 키패드에 띄우는가. 풀 밖의 값은 버튼 자체를 만들지 않는다.</summary>
        public bool IsAllowedDigit(int digit) => digit >= DigitMin && digit <= DigitMax;

        /// <summary>
        /// 제출 가능한 형식인가. <b>Host 와 같은 조건으로 UI 가 먼저 거른다</b> —
        /// 거르지 않고 보내면 조용히 버려져 사용자에게는 무반응으로 보인다.
        /// </summary>
        public bool IsSubmittable(string guess)
        {
            if (guess == null || guess.Length != DigitCount) { return false; }
            for (int i = 0; i < guess.Length; i++)
            {
                int digit = guess[i] - '0';
                if (!IsAllowedDigit(digit)) { return false; }
                // 중복 없음. 자릿수가 한 자리 수라 제자리 비교가 비트 집합보다 단순하고,
                // 풀이 넓어져도 32 개 제한에 걸리지 않는다.
                for (int j = 0; j < i; j++)
                {
                    if (guess[j] == guess[i]) { return false; }
                }
            }
            return true;
        }

        public bool Equals(SafeDialFormat other)
            => DigitCount == other.DigitCount && DigitMin == other.DigitMin && DigitMax == other.DigitMax;

        public override bool Equals(object obj) => obj is SafeDialFormat other && Equals(other);

        public override int GetHashCode() => (DigitCount * 397 + DigitMin) * 397 + DigitMax;

        public static bool operator ==(SafeDialFormat left, SafeDialFormat right) => left.Equals(right);

        public static bool operator !=(SafeDialFormat left, SafeDialFormat right) => !left.Equals(right);

        public override string ToString() => $"{DigitCount}자리 {DigitMin}~{DigitMax}";
    }
}
