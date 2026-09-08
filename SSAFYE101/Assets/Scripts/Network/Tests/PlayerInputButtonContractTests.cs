using System;
using System.Linq;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 입력 버튼 자리 계약 (S15P21E101-245, 계약 v1.2).
    ///
    /// <para>
    /// <b>이 표가 지키는 것은 값이 아니라 이름이다.</b> Interaction 은
    /// <c>Enum.GetName(typeof(PlayerInputButton), 6)</c> 이 <c>"Slot1"</c> 인지 보고서야
    /// 6번 비트를 읽는다. 값이 맞고 이름이 다르면 <b>예외도 로그도 없이</b> 손 전환이
    /// 꺼진 채 남는다 — 그래서 값 표와 이름 표를 따로 둔다.
    /// </para>
    ///
    /// <para>
    /// <b>역방향으로 확인할 것.</b> 이름 하나를 바꾸면 「이름」 항목만 깨지고 「값」 항목은
    /// 그대로 통과한다. 그 비대칭이 이 파일의 존재 이유다. 값 표만 있으면 이름 변경을
    /// 못 잡는다.
    /// </para>
    ///
    /// 자리 번호는 비트마스크가 아니라 비트의 위치다 — <c>[Flags]</c> 를 붙이지 않는
    /// 이유는 <c>PlayerInputButton</c> 의 주석에 있다.
    /// </summary>
    public class PlayerInputButtonContractTests
    {
        private static Type Enum_ => typeof(PlayerInputButton);

        // ────────────────────────────────────────────────────────────
        //  값 — 계약 v1.2 로 새로 붙인 다섯
        // ────────────────────────────────────────────────────────────

        [TestCase(PlayerInputButton.Slot1, 6)]
        [TestCase(PlayerInputButton.Slot2, 7)]
        [TestCase(PlayerInputButton.Slot3, 8)]
        [TestCase(PlayerInputButton.Slot4, 9)]
        [TestCase(PlayerInputButton.TrapWheel, 10)]
        public void 계약_v1_2_의_자리_번호(PlayerInputButton button, int expected)
        {
            Assert.AreEqual(expected, (int)button);
        }

        // ────────────────────────────────────────────────────────────
        //  값 — 기존 것은 하나도 움직이지 않는다
        // ────────────────────────────────────────────────────────────

        [TestCase(PlayerInputButton.Jump, 0)]
        [TestCase(PlayerInputButton.Sprint, 1)]
        [TestCase(PlayerInputButton.Interact, 2)]
        [TestCase(PlayerInputButton.Fire, 3)]
        [TestCase(PlayerInputButton.AltFire, 4)]
        [TestCase(PlayerInputButton.Drop, 5)]
        public void 기존_자리_번호는_그대로다(PlayerInputButton button, int expected)
        {
            Assert.AreEqual(expected, (int)button);
        }

        // ────────────────────────────────────────────────────────────
        //  이름 — Interaction 의 감지 조건과 같은 방식으로 본다
        // ────────────────────────────────────────────────────────────

        [TestCase(6, "Slot1")]
        [TestCase(7, "Slot2")]
        [TestCase(8, "Slot3")]
        [TestCase(9, "Slot4")]
        [TestCase(10, "TrapWheel")]
        public void 그_자리의_이름이_계약대로다(int bit, string expected)
        {
            // Interaction 의 SlotButtonContract 가 이 호출로 착륙을 감지한다.
            // 밑 형식이 무엇이든 그 enum 의 값으로 바꿔 이름을 읽는다 —
            // int 를 그대로 넘기면 byte 기반 enum 에서 던진다.
            var name = Enum.GetName(Enum_, Enum.ToObject(Enum_, bit));

            Assert.AreEqual(expected, name);
        }

        // ────────────────────────────────────────────────────────────
        //  빈 자리와 폭
        // ────────────────────────────────────────────────────────────

        [Test]
        public void 자리가_0부터_빈칸_없이_이어진다()
        {
            // 상한을 손으로 박지 않는다. 계약이 자라면 검사 범위도 같이 자라야 한다 —
            // 10 을 박아두면 11번 위에 생긴 빈칸을 조용히 놓친다.
            var max = Enum.GetValues(Enum_).Cast<int>().Max();

            for (var bit = 0; bit <= max; bit++)
            {
                Assert.IsNotNull(
                    Enum.GetName(Enum_, Enum.ToObject(Enum_, bit)),
                    $"{bit}번 자리가 비어 있다. 가운데를 비우면 그 자리를 읽는 쪽이 조용히 아무 일도 안 한다");
            }
        }

        [Test]
        public void 두_버튼이_같은_자리를_쓰지_않는다()
        {
            // 개수를 박아두는 방식은 쓰지 않았다. 올바른 append 에 오히려 실패하고,
            // 정작 「덮어쓰기」는 개수가 그대로라 못 잡는다 — 그건 위 값 표가 컴파일에서
            // 잡는다(지워진 이름을 [TestCase] 가 참조하므로).
            //
            // 개수 대신 중복을 본다. 두 버튼이 같은 비트를 쓰면 한쪽을 누를 때 다른 쪽도
            // 켜지고, 이것은 다른 어느 표도 확실히 잡지 못한다 — Enum.GetName 은 중복
            // 값에서 어느 이름을 돌려줄지 보장하지 않는다.
            var values = Enum.GetValues(Enum_).Cast<int>().ToArray();

            Assert.AreEqual(
                values.Length,
                values.Distinct().Count(),
                "두 버튼이 같은 자리 번호를 쓴다");
        }

        [Test]
        public void 자리_번호가_NetworkButtons_의_폭_안에_있다()
        {
            // NetworkButtons 는 32비트 묶음이다. 그 밖의 자리는 세팅해도 전달되지 않는다.
            foreach (PlayerInputButton button in Enum.GetValues(Enum_))
            {
                Assert.Less((int)button, 32, $"{button} 이 32비트 밖이다");
                Assert.GreaterOrEqual((int)button, 0, $"{button} 이 음수 자리다");
            }
        }
    }
}
