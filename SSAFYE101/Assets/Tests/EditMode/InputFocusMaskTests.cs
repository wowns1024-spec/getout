using GetOut.Core;
using GetOut.Network;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Player.Tests
{
    public class InputFocusMaskTests
    {
        // 이동·시선·모든 버튼을 켠 입력. 여기서 뭐가 꺼지는지를 본다
        private static PlayerInputData 전부켜진입력()
        {
            var d = new PlayerInputData { MoveDirection = Vector2.one, LookDelta = Vector2.one };
            for (int i = 0; i <= (int)PlayerInputButton.TrapWheel; i++) d.Buttons.Set(i, true);
            return d;
        }
        private static bool 켜짐(PlayerInputData d, PlayerInputButton b) => d.Buttons.IsSet((int)b);

        [Test]
        public void Modal은_이동_시선_모든버튼을_0으로_만든다()
        {
            var r = InputFocusMask.Apply(전부켜진입력(), InputFocusKind.Modal);
            Assert.AreEqual(Vector2.zero, r.MoveDirection);
            Assert.AreEqual(Vector2.zero, r.LookDelta);
            for (int i = 0; i <= (int)PlayerInputButton.TrapWheel; i++)
                Assert.IsFalse(r.Buttons.IsSet(i), $"bit {i}");
        }

        [Test]
        public void Panel은_제자리조작_이동시선Sprint_Fire_Drop_Slot_Wheel을_막고_Jump_AltFire_Interact는_통과시킨다()
        {
            var r = InputFocusMask.Apply(전부켜진입력(), InputFocusKind.Panel);
            // 막힘 — 금고 앞에서 움직이면 3m 이탈로 자동 취소되므로, 좌클릭은 총이 나가므로
            Assert.AreEqual(Vector2.zero, r.MoveDirection);
            Assert.AreEqual(Vector2.zero, r.LookDelta);
            Assert.IsFalse(켜짐(r, PlayerInputButton.Sprint));
            Assert.IsFalse(켜짐(r, PlayerInputButton.Fire));
            Assert.IsFalse(켜짐(r, PlayerInputButton.Drop));
            Assert.IsFalse(켜짐(r, PlayerInputButton.TrapWheel));
            for (int i = 0; i < 4; i++) Assert.IsFalse(r.Buttons.IsSet((int)PlayerInputButton.Slot1 + i), $"Slot{i + 1}");
            // 통과 — 미니게임 키(Jump), 조작 이탈(AltFire), 빠루(Interact)
            Assert.IsTrue(켜짐(r, PlayerInputButton.Jump));
            Assert.IsTrue(켜짐(r, PlayerInputButton.AltFire));
            Assert.IsTrue(켜짐(r, PlayerInputButton.Interact));
        }

        [Test]
        public void Overlay는_이동중선택_시선_Fire_AltFire_Interact_Drop_Slot_Wheel을_막고_이동_Sprint_Jump는_통과시킨다()
        {
            var r = InputFocusMask.Apply(전부켜진입력(), InputFocusKind.Overlay);
            // 막힘 — 커서로 부채꼴을 고르는 동안 캐릭터가 돌면 안 되고, 우클릭이 설치 취소로 새면 사고
            Assert.AreEqual(Vector2.zero, r.LookDelta);
            Assert.IsFalse(켜짐(r, PlayerInputButton.Fire));
            Assert.IsFalse(켜짐(r, PlayerInputButton.AltFire));
            Assert.IsFalse(켜짐(r, PlayerInputButton.Interact));
            Assert.IsFalse(켜짐(r, PlayerInputButton.Drop));
            Assert.IsFalse(켜짐(r, PlayerInputButton.TrapWheel));
            for (int i = 0; i < 4; i++) Assert.IsFalse(r.Buttons.IsSet((int)PlayerInputButton.Slot1 + i), $"Slot{i + 1}");
            // 통과 — 집주인이 함정 고르는 동안 뒷걸음질은 쳐야 한다
            Assert.AreEqual(Vector2.one, r.MoveDirection);
            Assert.IsTrue(켜짐(r, PlayerInputButton.Sprint));
            Assert.IsTrue(켜짐(r, PlayerInputButton.Jump));
        }
    }
}