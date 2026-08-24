using System;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 방 코드 정규화·검증 규칙 테스트.
    /// UI와 Network가 같은 함수를 쓰기로 합의했으므로, 여기 규칙이 곧 양쪽의 동작 기준이 된다.
    /// </summary>
    public class RoomCodeTests
    {
        // --- 성공 경로 ---

        [Test]
        public void 정상_코드는_그대로_통과한다()
        {
            Assert.IsTrue(RoomCode.TryNormalize("K7XM29", out var normalized));
            Assert.AreEqual("K7XM29", normalized);
        }

        [Test]
        public void 소문자는_대문자로_변환된다()
        {
            Assert.IsTrue(RoomCode.TryNormalize("k7xm29", out var normalized));
            Assert.AreEqual("K7XM29", normalized);
        }

        [Test]
        public void 공백과_하이픈은_제거된다()
        {
            Assert.IsTrue(RoomCode.TryNormalize(" K7-XM 29 ", out var normalized));
            Assert.AreEqual("K7XM29", normalized);
        }

        [Test]
        public void 전각_공백과_탭도_제거된다()
        {
            // char.IsWhiteSpace는 U+3000(전각 공백)과 탭을 포함한다.
            Assert.IsTrue(RoomCode.TryNormalize("K7\u3000XM\t29", out var normalized));
            Assert.AreEqual("K7XM29", normalized);
        }

        // --- 길이 ---

        [Test]
        public void 다섯자리는_거절한다()
        {
            Assert.IsFalse(RoomCode.TryNormalize("K7XM2", out _));
        }

        [Test]
        public void 일곱자리는_거절한다()
        {
            Assert.IsFalse(RoomCode.TryNormalize("K7XM299", out _));
        }

        // --- 허용 문자 ---

        [TestCase("K7XM2O", TestName = "혼동문자_O를_거절한다")]
        [TestCase("K7XM2I", TestName = "혼동문자_I를_거절한다")]
        [TestCase("K7XM20", TestName = "혼동문자_0을_거절한다")]
        [TestCase("K7XM21", TestName = "혼동문자_1을_거절한다")]
        [TestCase("K7XM2A", TestName = "모음_A를_거절한다")]
        [TestCase("K7XM2E", TestName = "모음_E를_거절한다")]
        [TestCase("K7XM2U", TestName = "모음_U를_거절한다")]
        public void 제외된_문자는_거절한다(string raw)
        {
            Assert.IsFalse(RoomCode.TryNormalize(raw, out _));
        }

        // --- 제거하지 않는 문자 ---

        [TestCase("K7XM2!", TestName = "느낌표는_제거하지_않고_거절한다")]
        [TestCase("K7XM_9", TestName = "언더스코어는_제거하지_않고_거절한다")]
        [TestCase("K7\u2013XM29", TestName = "ASCII가_아닌_대시는_제거하지_않고_거절한다")]
        [TestCase("K7XM2가", TestName = "한글은_거절한다")]
        public void 공백과_하이픈_외의_문자는_제거하지_않는다(string raw)
        {
            // 제거해버리면 "K7XM29!!!" 같은 입력이 정상 코드로 통과한다.
            Assert.IsFalse(RoomCode.TryNormalize(raw, out _));
        }

        [Test]
        public void 특수문자를_지우면_통과할_입력도_거절한다()
        {
            // 길이만 보면 제거 후 6자리가 되지만, 제거 대상이 아니므로 거절해야 한다.
            Assert.IsFalse(RoomCode.TryNormalize("K7XM29!!!", out _));
        }

        // --- 빈 입력과 방어 ---

        [Test]
        public void null은_거절한다()
        {
            Assert.IsFalse(RoomCode.TryNormalize(null, out var normalized));
            Assert.AreEqual(string.Empty, normalized);
        }

        [Test]
        public void 빈_문자열은_거절한다()
        {
            Assert.IsFalse(RoomCode.TryNormalize(string.Empty, out _));
        }

        [Test]
        public void 공백만_있는_입력은_거절한다()
        {
            Assert.IsFalse(RoomCode.TryNormalize("      ", out _));
        }

        [Test]
        public void 지나치게_긴_입력은_거절한다()
        {
            // 변조된 클라이언트가 거대한 문자열을 보내는 경우를 막는다.
            Assert.IsFalse(RoomCode.TryNormalize(new string(' ', 1000) + "K7XM29", out _));
        }

        [Test]
        public void 상한_길이_입력은_통과한다()
        {
            // 경계값. 정규화 전 길이가 정확히 MaxRawLength면 아직 허용한다.
            var raw = new string(' ', RoomCode.MaxRawLength - RoomCode.Length) + "K7XM29";

            Assert.AreEqual(RoomCode.MaxRawLength, raw.Length);
            Assert.IsTrue(RoomCode.TryNormalize(raw, out var normalized));
            Assert.AreEqual("K7XM29", normalized);
        }

        [Test]
        public void 상한을_한_글자_넘기면_거절한다()
        {
            // 경계값. 공백을 제거하면 유효한 코드지만, 상한이 내용보다 먼저 적용된다.
            // 계약에 명시된 동작이므로 UI도 같은 결과를 본다.
            var raw = new string(' ', RoomCode.MaxRawLength - RoomCode.Length + 1) + "K7XM29";

            Assert.AreEqual(RoomCode.MaxRawLength + 1, raw.Length);
            Assert.IsFalse(RoomCode.TryNormalize(raw, out _));
        }

        [Test]
        public void 실패하면_출력은_빈_문자열이다()
        {
            RoomCode.TryNormalize("K7XM2!", out var normalized);
            Assert.AreEqual(string.Empty, normalized);
        }

        // --- 생성기 ---

        [Test]
        public void 생성된_코드는_형식_검사를_통과한다()
        {
            var random = new Random(12345);

            for (var i = 0; i < 200; i++)
            {
                var code = RoomCodeGenerator.Generate(random);
                Assert.IsTrue(RoomCode.TryNormalize(code, out var normalized), $"생성 코드가 형식 검사에 실패: {code}");
                Assert.AreEqual(code, normalized, "생성 코드는 정규화 후에도 동일해야 한다");
            }
        }

        [Test]
        public void 생성된_코드는_허용_문자만_사용한다()
        {
            var random = new Random(777);

            for (var i = 0; i < 200; i++)
            {
                var code = RoomCodeGenerator.Generate(random);

                Assert.AreEqual(RoomCode.Length, code.Length);

                foreach (var c in code)
                {
                    Assert.IsTrue(RoomCode.Alphabet.IndexOf(c) >= 0, $"허용되지 않은 문자: {c}");
                }
            }
        }

        [Test]
        public void 같은_시드는_같은_코드를_만든다()
        {
            // 테스트 재현성을 위해 난수원을 주입받는 구조인지 확인한다.
            Assert.AreEqual(RoomCodeGenerator.Generate(new Random(42)), RoomCodeGenerator.Generate(new Random(42)));
        }

        [Test]
        public void 난수원이_null이면_예외를_던진다()
        {
            Assert.Throws<ArgumentNullException>(() => RoomCodeGenerator.Generate(null));
        }

        // --- 운영 생성기 (암호학적 난수원) ---

        [Test]
        public void 운영_생성기는_형식_검사를_통과한다()
        {
            for (var i = 0; i < 500; i++)
            {
                var code = RoomCodeGenerator.Generate();
                Assert.IsTrue(RoomCode.TryNormalize(code, out var normalized), $"생성 코드가 형식 검사에 실패: {code}");
                Assert.AreEqual(code, normalized, "생성 코드는 정규화 후에도 동일해야 한다");
            }
        }

        [Test]
        public void 운영_생성기는_알파벳_전체를_사용한다()
        {
            // 모듈로 편향 제거 로직이 특정 문자를 아예 배제하지 않는지 확인한다.
            // 29자 × 3000회 생성(18000자)이면 미출현 문자가 남을 확률은 사실상 0이다.
            var seen = new System.Collections.Generic.HashSet<char>();

            for (var i = 0; i < 3000; i++)
            {
                foreach (var c in RoomCodeGenerator.Generate())
                {
                    seen.Add(c);
                }
            }

            foreach (var c in RoomCode.Alphabet)
            {
                Assert.IsTrue(seen.Contains(c), $"한 번도 나오지 않은 문자: {c}");
            }
        }

        [Test]
        public void 운영_생성기는_매번_다른_코드를_만든다()
        {
            // 난수원이 고정값을 돌려주는 등 명백히 망가진 경우를 잡는다.
            var codes = new System.Collections.Generic.HashSet<string>();

            for (var i = 0; i < 100; i++)
            {
                codes.Add(RoomCodeGenerator.Generate());
            }

            Assert.Greater(codes.Count, 90, "100회 생성에서 중복이 지나치게 많다");
        }
    }
}
