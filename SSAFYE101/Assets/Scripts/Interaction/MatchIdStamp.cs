namespace GetOut.Interaction
{
    // 경기 번호 도장 — 명부가 선 순간의 경기 번호를 그 명부에 찍는 Host 로컬 규칙.
    //
    // 번호의 주인은 Network(경기 백엔드)이고 명부의 주인은 이쪽이다. 둘이 서는 순간이 갈릴 수 있다 —
    // 명부는 준비 국면 첫 틱에 서고, 번호는 경기 백엔드가 스폰될 때 선다. 명부가 먼저 서면 찍을
    // 번호가 없으므로, 그 사이를 「보류」로 들고 있다가 번호가 오면 찍는다.
    //
    // 보류에는 정체(표)가 붙는다. 늦게 온 번호가 「지금 명부」의 것인지 가리기 위해서다 —
    // A 경기 명부가 번호를 기다리는 사이 B 경기로 바뀌면, A 명부에 B 번호가 붙으면 안 된다.
    // 표는 명부가 설 때마다 올라가는 지역 카운터다. 표가 다르면 찍지 않고 버린다. 명부가 다시
    // 서면 옛 도장을 지우고 새 보류가 새 표로 생긴다 — 새 명부에 옛 번호가 붙지도 않는다.
    //
    // 0 은 「미설정」이다. 복제 기본값과 같아 아무도 넣지 않은 값이 곧 미설정이 되고, Network 의
    // 복제용 변환(MatchId.ToNetworkValue)은 유효한 번호에 0 을 내지 않는다.
    //
    // 찍는 것은 한 번이다. 찍힌 뒤에는 보류가 닫혀 같은 표로 다른 값이 와도 최초 도장이 남는다.
    public sealed class MatchIdStamp
    {
        public const int NotSet = 0;

        private int _tag;
        private bool _pending;

        // 찍힌 번호(복제용 int). 미설정이면 NotSet.
        public int Value { get; private set; } = NotSet;

        public bool IsSet => Value != NotSet;

        // 번호를 기다리는 중인가 — 참인 동안 공급자를 다시 본다.
        public bool IsPending => _pending;

        // 명부가 새로 섰다 — 옛 도장을 지우고 새 보류를 연다. 돌려주는 표가 이 보류의 정체이고,
        // 번호가 왔을 때 그 표를 들고 와야 찍힌다.
        public int BeginRoster()
        {
            Value = NotSet;
            _pending = true;
            _tag++;
            return _tag;
        }

        // 번호가 왔다 — 보류가 열려 있고, 표가 지금 명부의 것이고, 값이 미설정이 아닐 때만 찍는다.
        // 셋 중 하나라도 어긋나면 버린다(거짓). 표가 낡은 것이면 보류는 그대로 열려 있다.
        public bool TryStamp(int tag, int networkValue)
        {
            if (!_pending || tag != _tag || networkValue == NotSet)
            {
                return false;
            }
            Value = networkValue;
            _pending = false;
            return true;
        }

        // 보류를 닫는다 — 씬이 바뀌거나 경기가 끝났다. 이미 찍힌 값은 그대로다(결과에 붙은 번호는
        // 유효하다). 번호 없이 끝난 판은 이 뒤로 영영 미설정이다 — 늦게 온 번호를 붙이지 않는다.
        public void Cancel()
        {
            _pending = false;
        }
    }
}
