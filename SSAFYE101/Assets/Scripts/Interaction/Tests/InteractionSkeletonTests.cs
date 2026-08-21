using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // GetOut.Interaction 어셈블리 참조와 Test Runner 연결이 정상인지 확인하는 더미 테스트.
    // 실제 상호작용 규칙 테스트는 후속 Task에서 추가한다.
    public class InteractionSkeletonTests
    {
        [Test]
        public void InteractionAssembly_IsLinked()
        {
            Assert.That(InteractionModule.Name, Is.EqualTo("GetOut.Interaction"));
        }
    }
}
