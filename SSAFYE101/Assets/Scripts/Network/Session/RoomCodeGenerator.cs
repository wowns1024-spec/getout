using System;
using System.Security.Cryptography;

namespace GetOut.Network
{
    /// <summary>
    /// 방 코드를 생성한다. Host만 사용하며 UI는 호출하지 않는다.
    /// </summary>
    public static class RoomCodeGenerator
    {
        /// <summary>
        /// 운영용 난수원. 프로세스 수명 동안 유지한다.
        /// </summary>
        private static readonly RandomNumberGenerator SecureRandom = RandomNumberGenerator.Create();

        /// <summary>
        /// 모듈로 편향을 없애기 위한 바이트 상한.
        /// 256을 알파벳 크기로 나눈 나머지만큼은 앞쪽 문자에 더 배정되므로, 그 구간의 바이트는 버린다.
        /// 알파벳이 29자면 232 이상을 버리고 다시 뽑는다.
        /// </summary>
        private static readonly int UnbiasedByteLimit = 256 - (256 % RoomCode.Alphabet.Length);

        /// <summary>
        /// 방 코드를 생성한다. 운영에서 사용하는 경로다.
        /// 암호학적으로 안전한 난수원을 쓰는 이유는, 코드가 예측 가능하면
        /// 참가 요청 제한만으로는 남의 방 진입을 막을 수 없기 때문이다.
        /// 기존 세션과 충돌하면 호출부에서 다시 부른다. 충돌 판정은 Fusion의 GameIdAlreadyExists로 한다.
        /// </summary>
        public static string Generate()
        {
            var chars = new char[RoomCode.Length];
            var buffer = new byte[RoomCode.Length];
            var filled = 0;

            while (filled < chars.Length)
            {
                SecureRandom.GetBytes(buffer);

                for (var i = 0; i < buffer.Length && filled < chars.Length; i++)
                {
                    // 편향 구간의 바이트는 버리고 다음 바이트를 쓴다.
                    if (buffer[i] >= UnbiasedByteLimit) { continue; }

                    chars[filled] = RoomCode.Alphabet[buffer[i] % RoomCode.Alphabet.Length];
                    filled++;
                }
            }

            return new string(chars);
        }

        /// <summary>
        /// 난수원을 지정해 생성한다. <b>테스트 전용</b>이다.
        /// 같은 시드로 결과를 재현하기 위한 통로이며, 운영 코드는 <see cref="Generate()"/>를 쓴다.
        /// </summary>
        public static string Generate(Random random)
        {
            if (random == null) { throw new ArgumentNullException(nameof(random)); }

            var chars = new char[RoomCode.Length];

            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = RoomCode.Alphabet[random.Next(RoomCode.Alphabet.Length)];
            }

            return new string(chars);
        }
    }
}
