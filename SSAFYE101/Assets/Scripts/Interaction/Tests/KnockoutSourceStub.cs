using System.Collections.Generic;

namespace GetOut.Interaction.Tests
{
    // IKnockoutSource 테스트 스텁 — 실측은 Player 어댑터 몫.
    // 케이블타이 단위·시나리오 테스트가 공유한다 (파일마다 복제하지 않는다).
    internal sealed class KnockoutSourceStub : IKnockoutSource
    {
        private readonly Dictionary<int, float> _remainingByActor = new Dictionary<int, float>();

        public void SetKnockedOut(int actorId, float remainingSeconds)
        {
            _remainingByActor[actorId] = remainingSeconds;
        }

        public void EndKnockout(int actorId)
        {
            _remainingByActor.Remove(actorId);
        }

        public bool TryGetKnockoutRemaining(int actorId, out float remainingSeconds)
        {
            return _remainingByActor.TryGetValue(actorId, out remainingSeconds);
        }
    }
}
