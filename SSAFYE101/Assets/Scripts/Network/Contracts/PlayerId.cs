using System;

namespace GetOut.Network
{
    /// <summary>
    /// 플레이어 식별자.
    ///
    /// Photon Fusion의 PlayerRef를 감싸 UI 계층에 SDK 타입이 노출되지 않게 한다.
    /// GIT_RULES 4장의 어댑터 경계 요구에 따른 것이며, 네트워크 솔루션이 교체되어도
    /// UI 코드가 영향을 받지 않게 하는 것이 목적이다.
    ///
    /// 값은 Host가 부여한다. 클라이언트가 임의로 생성하지 않는다.
    /// </summary>
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        /// <summary>미지정 상태. 데이터가 아직 도착하지 않은 경우에 사용한다.</summary>
        public static readonly PlayerId None = new PlayerId(0);

        public int Value { get; }

        public PlayerId(int value)
        {
            Value = value;
        }

        public bool IsValid => Value != 0;

        public bool Equals(PlayerId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);

        public override int GetHashCode() => Value;

        public override string ToString() => $"Player({Value})";

        public static bool operator ==(PlayerId left, PlayerId right) => left.Equals(right);

        public static bool operator !=(PlayerId left, PlayerId right) => !left.Equals(right);
    }
}
