using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 로비 대체 이름 생성 테스트 (-491). 영문 형용사+명사+숫자.
    /// 랜덤이라 값은 못 박고, 매 호출이 형식·길이·범위를 지키는지와 다양성을 본다.
    /// </summary>
    public class BuildPlaceholderNameTests
    {
        private const int Samples = 200;

        [Test]
        public void 형식은_영문뒤에_숫자다()
        {
            for (int i = 0; i < Samples; i++)
            {
                string name = FusionLobbyBackend.BuildPlaceholderName();
                Assert.IsTrue(Regex.IsMatch(name, "^[A-Za-z]+[0-9]{1,4}$"),
                    $"형식이 어긋난다(형용사+명사+숫자여야): {name}");
            }
        }

        [Test]
        public void 서른두자를_넘지_않는다()
        {
            // NetworkString<_32> 로 복제되므로 32자를 넘으면 Fusion 이 잘라낸다.
            for (int i = 0; i < Samples; i++)
            {
                string name = FusionLobbyBackend.BuildPlaceholderName();
                Assert.LessOrEqual(name.Length, 32, name);
            }
        }

        [Test]
        public void 끝의_숫자는_0에서_9999다()
        {
            for (int i = 0; i < Samples; i++)
            {
                string name = FusionLobbyBackend.BuildPlaceholderName();
                Match m = Regex.Match(name, "([0-9]+)$");
                Assert.IsTrue(m.Success, $"끝에 숫자가 없다: {name}");
                int number = int.Parse(m.Groups[1].Value);
                Assert.GreaterOrEqual(number, 0, name);
                Assert.LessOrEqual(number, 9999, name);
            }
        }

        [Test]
        public void 여러_번_부르면_다양하게_나온다()
        {
            // 조합 공간(형용사×명사×100)이 커 100번이면 대부분 유일해야 한다.
            // 랜덤이라 문턱은 넉넉히 잡는다 — 같은 로비 중복 최소화의 근거.
            var set = new HashSet<string>();
            for (int i = 0; i < 100; i++) { set.Add(FusionLobbyBackend.BuildPlaceholderName()); }
            Assert.Greater(set.Count, 50, $"다양성이 부족하다: {set.Count}종");
        }
    }
}
