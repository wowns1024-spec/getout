using System;

namespace GetOut.Network
{
    /// <summary>
    /// 「등록해 둔 것을 이 사람이 해제해도 되는가」 하나만 판정한다.
    ///
    /// <para>
    /// <b>훅이 둘이라 함수로 모았다.</b> 경기 시작 검사와 관전 대상 술어가 같은
    /// 판정을 쓴다. 두 곳에 같은 두 줄을 두면 한쪽만 고치고 다 고쳤다고 쓰게 된다.
    /// </para>
    ///
    /// <para>
    /// <b><see cref="NetworkServices"/> 안에 있으면 EditMode 가 한 줄도 안 덮는다</b> —
    /// 그쪽은 <c>MonoBehaviour</c> 라 필드를 밖에서 볼 수 없다. 판정만 빼내면
    /// 표가 그대로 테스트가 된다.
    /// </para>
    /// </summary>
    public static class RegistrationOwnership
    {
        /// <summary>
        /// <paramref name="candidate"/> 가 지금 등록된 <paramref name="registered"/> 와
        /// 같은 것인지. <b>같을 때만 해제해도 된다.</b>
        /// </summary>
        /// <remarks>
        /// <b>참조가 아니라 델리게이트 값으로 비교한다.</b> <c>event -=</c> 와 같은
        /// 규약이다. <see cref="Delegate.Equals(object)"/> 는 대상과 메서드가 같으면
        /// 참이라, 호출자가 델리게이트를 필드에 담아 두지 않아도 된다.
        ///
        /// <para>
        /// <b>참조로 비교하면 조용히 실패한다.</b> 메서드 그룹
        /// (<c>Register(Check)</c> · <c>Unregister(Check)</c>) 은 호출 지점마다 새
        /// 델리게이트를 만들어서, 참조 비교로는 영원히 같지 않다. <b>호출자가 필드에
        /// 담아야만 동작하는 표면은 계약이 아니다.</b>
        /// </para>
        ///
        /// <para>
        /// <b><c>null</c> 후보는 거짓이다.</b> 해제할 대상을 말하지 않은 것이므로
        /// 지울 근거가 없다. 등록된 것이 없을 때도 거짓이다 — 비울 것이 없다.
        /// </para>
        /// </remarks>
        public static bool CanRelease<T>(T registered, T candidate) where T : Delegate
        {
            if (candidate == null) { return false; }

            // Equals 가 대상·메서드를 본다.
            //
            // 이 줄을 candidate == registered 로 바꾸지 않는다. T 가 타입 매개변수라
            // == 는 Delegate 의 연산자를 타지 않고 참조 비교가 된다 — 컴파일도 되고
            // 경고도 없이, 이 함수가 막으려던 조용한 실패가 그대로 되살아난다.
            return candidate.Equals(registered);
        }
    }
}
