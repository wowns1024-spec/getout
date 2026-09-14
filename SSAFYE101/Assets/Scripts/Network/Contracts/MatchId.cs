using System;

namespace GetOut.Network
{
    /// <summary>
    /// 경기 한 판의 식별자. <b>「이 데이터가 이 경기 것인가」를 가리는 값이다.</b>
    ///
    /// <para>
    /// <b>왜 필요한가.</b> 결과 조립은 명부·개인 결과·종료 사유를 각각 다른 곳에서
    /// 읽어 모은다. 그 사이에 경기가 바뀌면 <b>서로 다른 경기의 조각이 한 결과로
    /// 묶인다</b> — 예외도 로그도 나지 않고 화면에 남의 경기 결과가 뜬다.
    /// 조각마다 이 번호를 붙여 두고 조립 때 대조하는 것이 그 방어다
    /// (S15P21E101-343).
    /// </para>
    ///
    /// <para>
    /// <b>안쪽 값을 그대로 노출하지 않는다.</b> 꺼내려면
    /// <see cref="ToNetworkValue"/> 를 지나야 한다. <c>int</c> 로 드러내 두면
    /// 복제용 값과 배열 인덱스·개수 같은 다른 <c>int</c> 가 서로 섞여도 컴파일이
    /// 통과한다. <b>복제 경계에서만 <c>int</c> 가 되는 것이 이 타입의 목적이다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>복제는 이 타입이 하지 않는다.</b> 번호를 명부 옆에 실어 보내는 것은
    /// 조립 쪽(Interaction)이고, 여기는 그 왕복에 쓸 두 변환만 낸다.
    /// </para>
    /// </summary>
    public readonly struct MatchId : IEquatable<MatchId>
    {
        /// <summary>
        /// 미설정. <b>경기 백엔드가 아직 서지 않았거나 이미 놓인 상태다.</b>
        ///
        /// <para>
        /// <b><c>default(MatchId)</c> 가 이 값인 것이 중요하다.</b> 구조체는 어디서든
        /// 기본값으로 만들어질 수 있어서, 기본값이 유효한 번호였다면 <b>초기화를 잊은
        /// 자리가 「0번 경기」로 조용히 통과한다.</b>
        /// </para>
        /// </summary>
        public static readonly MatchId None = default;

        private readonly int _value;

        private MatchId(int value)
        {
            _value = value;
        }

        /// <summary>
        /// 형식상 유효한 번호인가. <b>「지금 경기의 것인가」와는 다르다.</b>
        ///
        /// <para>
        /// 지난 경기의 번호도 여기서는 <c>true</c> 다. 지금 경기인지는
        /// <c>NetworkServices.TryGetCurrentMatchId</c> 가 답한다 — 그쪽은 경기
        /// 백엔드가 붙어 있을 때만 <c>true</c> 를 낸다.
        /// </para>
        /// </summary>
        public bool IsValid => _value != 0;

        /// <summary>
        /// 복제에 실을 값. <b><see cref="FromNetworkValue"/> 로만 되돌린다.</b>
        /// </summary>
        public int ToNetworkValue() => _value;

        /// <summary>
        /// 복제돼 온 값을 되돌린다. <b>0 은 <see cref="None"/> 이 된다</b> —
        /// 복제 필드의 초기값이 0 이라, 아직 아무것도 안 실린 상태가 그대로
        /// 미설정으로 읽힌다.
        /// </summary>
        public static MatchId FromNetworkValue(int value) => new MatchId(value);

        public bool Equals(MatchId other) => _value == other._value;

        public override bool Equals(object obj) => obj is MatchId other && Equals(other);

        public override int GetHashCode() => _value;

        public override string ToString() => IsValid ? $"Match({_value})" : "Match(none)";

        public static bool operator ==(MatchId left, MatchId right) => left.Equals(right);

        public static bool operator !=(MatchId left, MatchId right) => !left.Equals(right);
    }
}
