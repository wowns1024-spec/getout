using GetOut.Core;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 원인 장부 — 「거는 쪽이 적고, 지금 걸린 종류와 맞을 때만 답한다」가 전부다.
    // 상태의 정본은 Player 의 체력 상태라, 장부가 사실을 만들지 않고 따라가는지를 잰다.
    public sealed class IncapacitationCauseLedgerTests
    {
        private const int Thief = 11;
        private const int Other = 12;

        [Test]
        public void 적은_원인을_같은_종류가_걸려_있는_동안_답한다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Asleep, IncapacitationCause.TranquilizerGun);

            Assert.AreEqual(IncapacitationCause.TranquilizerGun, ledger.CauseOf(Thief, IncapacitationKind.Asleep));
        }

        // 상태가 풀리는 순간은 우리가 못 본다(Player 의 타이머가 끝낸다). 종류가 없으면 원인도 없다.
        [Test]
        public void 상태가_풀리면_원인도_비워진다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Asleep, IncapacitationCause.TranquilizerGun);

            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Thief, IncapacitationKind.None));
        }

        // 옛 원인이 새 상태에 붙으면 "테이저에 기절했다" 같은 거짓말이 화면에 뜬다.
        [Test]
        public void 종류가_바뀌면_옛_원인이_따라오지_않는다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Disabled, IncapacitationCause.TaserGun);

            // 그 뒤 체력이 깎여 기절 — 우리가 건 것이 아니다.
            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Thief, IncapacitationKind.KnockedOut));
        }

        [Test]
        public void 같은_종류를_다시_걸면_마지막_원인이_이긴다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Disabled, IncapacitationCause.Trap);
            ledger.NoteApplied(Thief, IncapacitationKind.Disabled, IncapacitationCause.TaserGun);

            Assert.AreEqual(IncapacitationCause.TaserGun, ledger.CauseOf(Thief, IncapacitationKind.Disabled));
        }

        [Test]
        public void 원인은_배우별로_갈린다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.KnockedOut, IncapacitationCause.CableTie);

            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Other, IncapacitationKind.KnockedOut));
        }

        // None 을 거는 길은 없다 — 그것은 해제다. 들어오면 기록을 지운다.
        [Test]
        public void None을_적으면_기록이_지워진다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Asleep, IncapacitationCause.TranquilizerGun);
            ledger.NoteApplied(Thief, IncapacitationKind.None, IncapacitationCause.TranquilizerGun);

            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Thief, IncapacitationKind.Asleep));
        }

        [Test]
        public void 잊으면_같은_번호로_돌아와도_옛_원인이_없다()
        {
            var ledger = new IncapacitationCauseLedger();
            ledger.NoteApplied(Thief, IncapacitationKind.Asleep, IncapacitationCause.TranquilizerGun);
            ledger.Forget(Thief);

            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Thief, IncapacitationKind.Asleep));
        }

        // 우리가 아무것도 걸지 않은 배우 — 체력 소진 기절이 이 모양으로 온다.
        [Test]
        public void 적은_적_없는_배우는_원인이_없다()
        {
            var ledger = new IncapacitationCauseLedger();

            Assert.AreEqual(IncapacitationCause.Unknown, ledger.CauseOf(Thief, IncapacitationKind.KnockedOut));
        }
    }
}
