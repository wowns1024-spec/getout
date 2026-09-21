using System;
using System.Linq;
using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    // 바닥 장비 안내의 키 표 — 이름은 빠짐이 없어야 하고, 용도 안내는 확정된 종류에만 있어야 한다.
    //
    // 이름이 비면 프롬프트가 「· 장비」로 되돌아가 무엇을 줍는지 못 읽는다. 종류가 늘 때 조용히
    // 그 상태가 되는 것을 여기서 잡는다.
    public sealed class InteractionPromptCopyKeysTests
    {
        private static EquipmentKind[] AllKinds => (EquipmentKind[])Enum.GetValues(typeof(EquipmentKind));

        [Test]
        public void EveryEquipmentKindHasName()
        {
            foreach (EquipmentKind kind in AllKinds)
            {
                Assert.IsFalse(string.IsNullOrEmpty(InteractionPromptCopyKeys.Equipment(kind)),
                    kind + " 이름 키가 없다 — 프롬프트가 「· 장비」로 되돌아간다");
            }
        }

        [Test]
        public void NameKeysAreDistinct()
        {
            string[] keys = AllKinds.Select(InteractionPromptCopyKeys.Equipment).ToArray();
            Assert.AreEqual(keys.Length, keys.Distinct().Count(), "두 종류가 같은 이름 키를 쓴다");
        }

        // 2026-09-20 사용자 확정 — 이 다섯만 문안이 있다. 락픽·마취총·테이저건은 이름만 뜬다.
        [Test]
        public void HintsExistOnlyForConfirmedKinds()
        {
            EquipmentKind[] withHint = { EquipmentKind.Scissors, EquipmentKind.Crowbar, EquipmentKind.FryingPan,
                EquipmentKind.BaseballBat, EquipmentKind.CableTie };
            foreach (EquipmentKind kind in AllKinds)
            {
                string hint = InteractionPromptCopyKeys.EquipmentHint(kind);
                if (withHint.Contains(kind)) Assert.IsFalse(string.IsNullOrEmpty(hint), kind + " 용도 안내 키가 없다");
                else Assert.IsNull(hint, kind + " 은 문안이 미정인데 안내 키가 생겼다");
            }
        }

        // 빈 안내는 줄 자체를 접는다 — 빈 둘째 줄이 패널 높이만 늘리는 일이 없어야 한다.
        [Test]
        public void SnapshotWithoutHintKeepsAccessibleTextUnchanged()
        {
            var plain = new InteractionPromptSnapshot("t", InteractionPromptState.Available, "E", "상호작용", "· 장비");
            Assert.IsNull(plain.Hint);
            Assert.AreEqual("상호작용 · 장비", plain.AccessibleText);
        }

        [Test]
        public void SnapshotHintJoinsAccessibleTextAndSurvivesProgress()
        {
            var hinted = new InteractionPromptSnapshot("t", InteractionPromptState.Available, "E", "상호작용", "· 가위",
                hint: "묶여있는 동료에게 도움을 줄 수 있을 것 같다.");
            Assert.AreEqual("상호작용 · 가위 묶여있는 동료에게 도움을 줄 수 있을 것 같다.", hinted.AccessibleText);
            Assert.AreEqual(hinted.Hint, hinted.WithProgress(.5f).Hint);
        }

        // 같은 대상이라도 안내가 바뀌면 다시 그려야 한다.
        [Test]
        public void HintParticipatesInContentComparison()
        {
            var a = new InteractionPromptSnapshot("t", InteractionPromptState.Available, "E", "상호작용", "· 가위", hint: "가");
            var b = new InteractionPromptSnapshot("t", InteractionPromptState.Available, "E", "상호작용", "· 가위", hint: "나");
            Assert.IsFalse(a.SameContent(b));
            Assert.IsTrue(a.SameContent(new InteractionPromptSnapshot("t", InteractionPromptState.Available, "E", "상호작용", "· 가위", hint: "가")));
        }
    }
}
