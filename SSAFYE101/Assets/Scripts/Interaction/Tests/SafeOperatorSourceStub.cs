namespace GetOut.Interaction.Tests
{
    // ISafeOperatorSource 테스트 스텁 — 실측은 금고 조작 규칙 객체(후속) 몫.
    // 빠루 단위·시나리오 테스트가 공유한다 (파일마다 복제하지 않는다).
    internal sealed class SafeOperatorSourceStub : ISafeOperatorSource
    {
        private bool _hasOperator;
        private int _operatorId;

        public void Grant(int actorId)
        {
            _hasOperator = true;
            _operatorId = actorId;
        }

        public void Release()
        {
            _hasOperator = false;
            _operatorId = 0;
        }

        public bool TryGetOperator(out int actorId)
        {
            actorId = _operatorId;
            return _hasOperator;
        }
    }
}
