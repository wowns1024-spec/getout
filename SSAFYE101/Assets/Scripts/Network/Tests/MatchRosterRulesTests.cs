using System.Linq;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 로비 명부를 본게임 명부로 옮기는 규칙 테스트.
    ///
    /// <para>
    /// <b>이 판정을 <c>NetworkServices</c> 안에 두면 표를 그릴 수 없다.</b>
    /// 세울 수는 있다 — EditMode 의 <c>AddComponent</c> 는 <c>Awake</c> 를 부르지
    /// 않으므로 공개 메서드는 부를 수 있다. 못 하는 것은 <b>private 필드를 보는 것</b>이라,
    /// 갈래마다 상태를 넣고 답을 읽는 표가 안 만들어진다.
    /// 순서와 포함 여부는 조용히 틀리는 종류라 — 화면에 사람이 하나 빠져도 예외가 안 난다 —
    /// 순수 함수로 빼서 여기서 잡는다.
    /// </para>
    /// </summary>
    public sealed class MatchRosterRulesTests
    {
        /// <summary>
        /// 테스트가 읽히게 만드는 도구. 대부분은 이름·역할·순번만 보므로 나머지는 고정한다.
        /// <b>방장·본인 여부만 선택 인자로 열어 뒀다</b> — 기본값이 거짓이라
        /// 그 둘을 보지 않는 테스트는 이 인자가 있는지도 몰라도 된다.
        /// </summary>
        private static LobbyPlayerInfo Player(
            int id,
            string name,
            FinalRole role,
            int stableOrder,
            bool isHost = false,
            bool isSelf = false)
            => new LobbyPlayerInfo(
                new PlayerId(id),
                name,
                isHost: isHost,
                isSelf: isSelf,
                RolePreference.Thief,
                ReadyState.Waiting,
                role,
                wasRandomlyAssigned: false,
                stableOrder);

        // ─── 순서 ─────────────────────────────────────────────────────

        /// <summary>
        /// <b>StableOrder 오름차순.</b> Host 와 Client 가 같은 순서를 봐야 한다 —
        /// UI 가 목록 순서대로 슬롯을 만드는데 피어마다 순서가 다르면 같은 화면이
        /// 서로 다르게 그려진다.
        /// </summary>
        [Test]
        public void StableOrder_오름차순으로_정렬한다()
        {
            var input = new[]
            {
                Player(3, "C", FinalRole.Thief, stableOrder: 2),
                Player(1, "A", FinalRole.Homeowner, stableOrder: 0),
                Player(2, "B", FinalRole.Thief, stableOrder: 1),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(result.Select(p => p.DisplayName), Is.EqualTo(new[] { "A", "B", "C" }));
        }

        /// <summary>
        /// <b>같은 순번이면 PlayerId 로 가른다.</b> <c>List.Sort</c> 는 불안정 정렬이라
        /// 같은 값이 둘 있으면 피어마다 순서가 갈릴 수 있다 — 그러면 정렬한 이유가 사라진다.
        /// </summary>
        [Test]
        public void 같은_순번이면_PlayerId_로_가른다()
        {
            var input = new[]
            {
                Player(9, "나중", FinalRole.Thief, stableOrder: 5),
                Player(4, "먼저", FinalRole.Thief, stableOrder: 5),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(result.Select(p => p.DisplayName), Is.EqualTo(new[] { "먼저", "나중" }));
        }

        // ─── 포함 여부 ─────────────────────────────────────────────────

        /// <summary>
        /// <b>Unassigned 를 빼지 않는다.</b> 빼면 그 사람이 UI 명부에서 사라진다.
        /// 카운트다운이 끝나면 전원 확정되므로 정상 흐름에는 없지만, 나왔을 때
        /// <b>사라지는 것보다 역할 없이 보이는 편이 낫다.</b>
        ///
        /// <para>
        /// <c>NetworkServices.CaptureRoles</c> 는 반대로 <c>Unassigned</c> 를 뺀다 —
        /// 그쪽은 「자리를 고르는」 용도라 「모른다」와 구분해야 해서다. 두 판정이
        /// 다른 것이 의도다.
        /// </para>
        /// </summary>
        [Test]
        public void 역할이_없는_사람도_명부에_남는다()
        {
            var input = new[]
            {
                Player(1, "역할없음", FinalRole.Unassigned, stableOrder: 0),
                Player(2, "도둑", FinalRole.Thief, stableOrder: 1),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].Role, Is.EqualTo(FinalRole.Unassigned));
        }

        /// <summary>이름·역할·식별자가 그대로 옮겨져야 한다. 옮기는 것이 이 함수의 전부다.</summary>
        [Test]
        public void 이름과_역할과_식별자를_그대로_옮긴다()
        {
            var input = new[] { Player(7, "Player 7", FinalRole.Homeowner, stableOrder: 0) };

            var result = MatchRosterRules.Build(input);

            Assert.That(result[0].Id, Is.EqualTo(new PlayerId(7)));
            Assert.That(result[0].DisplayName, Is.EqualTo("Player 7"));
            Assert.That(result[0].Role, Is.EqualTo(FinalRole.Homeowner));
        }

        // ─── 방장·본인 여부 ─────────────────────────────────────────────

        /// <summary>
        /// <b>방장 여부를 그대로 옮긴다.</b> 본게임에는 이것을 물을 곳이 없어서
        /// (로비 서비스가 닫힌다) 이 명부가 유일한 출처가 된다.
        /// </summary>
        [Test]
        public void 방장_여부를_그대로_옮긴다()
        {
            var input = new[]
            {
                Player(1, "방장", FinalRole.Homeowner, stableOrder: 0, isHost: true),
                Player(2, "손님", FinalRole.Thief, stableOrder: 1),
            };

            var result = MatchRosterRules.Build(input);

            Assert.IsTrue(result[0].IsHost, "방장이 방장으로 옮겨져야 한다");
            Assert.IsFalse(result[1].IsHost, "손님이 방장이 되면 안 된다");
        }

        /// <summary>
        /// <b>본인 여부를 그대로 옮긴다.</b> 피어별 값이므로 이 함수는 판정하지 않고
        /// 받은 값을 옮기기만 한다 — 판정은 로비가 보는 사람 기준으로 이미 끝냈다.
        /// </summary>
        [Test]
        public void 본인_여부를_그대로_옮긴다()
        {
            var input = new[]
            {
                Player(1, "남", FinalRole.Homeowner, stableOrder: 0),
                Player(2, "나", FinalRole.Thief, stableOrder: 1, isSelf: true),
            };

            var result = MatchRosterRules.Build(input);

            Assert.IsFalse(result[0].IsSelf);
            Assert.IsTrue(result[1].IsSelf);
        }

        /// <summary>
        /// <b>정렬 뒤에도 값이 사람을 따라간다.</b> 이 함수는 옮기기 전에 정렬하는데,
        /// 색인을 하나라도 헷갈리면 <b>남의 방장·본인 표시가 내게 붙는다.</b>
        /// 예외도 로그도 나지 않고, 화면에서는 남의 결과가 자기 결과로 강조된다.
        ///
        /// <para>
        /// 그래서 입력 순서를 정렬 결과와 <b>반대로</b> 준다. 정렬을 하지 않거나
        /// 값을 원래 순서로 붙이면 두 단정이 동시에 뒤집힌다.
        /// </para>
        /// </summary>
        [Test]
        public void 정렬_뒤에도_값이_사람을_따라간다()
        {
            var input = new[]
            {
                Player(1, "나중", FinalRole.Homeowner, stableOrder: 9, isHost: true),
                Player(2, "먼저", FinalRole.Thief, stableOrder: 1, isSelf: true),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(result[0].DisplayName, Is.EqualTo("먼저"), "정렬이 먼저 일어나야 한다");
            Assert.IsTrue(result[0].IsSelf, "본인 표시가 그 사람을 따라와야 한다");
            Assert.IsFalse(result[0].IsHost, "방장 표시가 남에게 붙으면 안 된다");

            Assert.That(result[1].DisplayName, Is.EqualTo("나중"));
            Assert.IsTrue(result[1].IsHost);
            Assert.IsFalse(result[1].IsSelf);
        }

        /// <summary>
        /// <b>본인이 아무도 아니면 전원 거짓이다.</b> 명부에 없는 사람이 읽을 때가 있다.
        ///
        /// <para>
        /// <b>없는데 하나 만들어내지 않는다.</b> 첫 항목이나 방장으로 대체하면
        /// 「내가 명부에 없다」와 「내가 첫 번째다」가 구분되지 않는다.
        /// 소비자도 대체하지 않기로 했으므로, 0개가 0개로 도착해야 그 약속이 성립한다.
        /// </para>
        /// </summary>
        [Test]
        public void 본인이_아무도_아니면_전원_거짓이다()
        {
            var input = new[]
            {
                Player(1, "가", FinalRole.Homeowner, stableOrder: 0, isHost: true),
                Player(2, "나", FinalRole.Thief, stableOrder: 1),
                Player(3, "다", FinalRole.Thief, stableOrder: 2),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(result.Count(p => p.IsSelf), Is.EqualTo(0), "없으면 없는 대로 와야 한다");
            Assert.That(result.Count(p => p.IsHost), Is.EqualTo(1), "방장은 그대로 하나다");
        }

        /// <summary>
        /// <b>세는 함수가 정상 명부에서 각각 하나를 돌려준다.</b> 이 값으로 부르는 쪽이
        /// 「조용히 틀렸는지」를 판정하므로, 정상에서 1 이 아니면 경고가 매 경기 뜬다.
        /// </summary>
        [Test]
        public void 정상_명부에서는_방장도_본인도_하나다()
        {
            var input = new[]
            {
                Player(1, "방장", FinalRole.Homeowner, stableOrder: 0, isHost: true),
                Player(2, "나", FinalRole.Thief, stableOrder: 1, isSelf: true),
                Player(3, "남", FinalRole.Thief, stableOrder: 2),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(MatchRosterRules.CountHosts(result), Is.EqualTo(1));
            Assert.That(MatchRosterRules.CountSelves(result), Is.EqualTo(1));
        }

        /// <summary>
        /// <b>표시가 없으면 0 이고, null 도 0 이다.</b> 부르는 쪽이 이 값을 「1 이 아니면
        /// 경고」로 쓰므로 던지면 안 된다 — 씬 로드 완료 경로에서 예외가 나면
        /// 뒤따르는 알림까지 죽는다.
        ///
        /// <para>
        /// 방장 0 과 본인 0 은 <b>다른 원인</b>이라 따로 센다. 방장이 0 이면 방장 id 가
        /// 아직 복제되지 않은 것이고, 본인이 0 이면 복제된 목록에 자기가 없는 것이다.
        /// </para>
        /// </summary>
        [Test]
        public void 표시가_없으면_0_이고_null_도_0_이다()
        {
            var input = new[]
            {
                Player(1, "가", FinalRole.Homeowner, stableOrder: 0),
                Player(2, "나", FinalRole.Thief, stableOrder: 1),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(MatchRosterRules.CountHosts(result), Is.EqualTo(0));
            Assert.That(MatchRosterRules.CountSelves(result), Is.EqualTo(0));

            Assert.That(MatchRosterRules.CountHosts(null), Is.EqualTo(0), "null 에 던지지 않는다");
            Assert.That(MatchRosterRules.CountSelves(null), Is.EqualTo(0), "null 에 던지지 않는다");
        }

        /// <summary>
        /// <b>본인 칸의 식별자를 돌려준다.</b> 부르는 쪽이 이 값을 그 피어의 실제
        /// 식별자와 비교한다 — 개수만 보면 「하나 있다」와 「맞는 사람이 하나 있다」가
        /// 구분되지 않기 때문이다.
        /// </summary>
        [Test]
        public void 본인_칸의_식별자를_돌려준다()
        {
            var input = new[]
            {
                Player(1, "남", FinalRole.Homeowner, stableOrder: 0, isHost: true),
                Player(7, "나", FinalRole.Thief, stableOrder: 1, isSelf: true),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(MatchRosterRules.FindSelfId(result), Is.EqualTo(new PlayerId(7)));
        }

        /// <summary>
        /// <b>본인이 없으면 None 이다.</b> 부르는 쪽은 이 값이 무효면 비교하지 않는다 —
        /// 모르는 것을 틀렸다고 하지 않는다.
        ///
        /// <para>
        /// null 에도 던지지 않는다. 이 값을 쓰는 자리가 씬 로드 완료 경로라
        /// 거기서 예외가 나면 그 뒤가 같이 죽는다.
        /// </para>
        /// </summary>
        [Test]
        public void 본인이_없으면_None_이고_null_도_None_이다()
        {
            var input = new[]
            {
                Player(1, "가", FinalRole.Homeowner, stableOrder: 0, isHost: true),
                Player(2, "나", FinalRole.Thief, stableOrder: 1),
            };

            var result = MatchRosterRules.Build(input);

            Assert.That(MatchRosterRules.FindSelfId(result), Is.EqualTo(PlayerId.None));
            Assert.That(MatchRosterRules.FindSelfId(null), Is.EqualTo(PlayerId.None));
        }

        // ─── 없는 입력 ─────────────────────────────────────────────────

        /// <summary>
        /// <b>null·빈 목록도 정상이다.</b> 로비를 안 지나고 씬을 직접 연 단독 검증에는
        /// 원천이 없다. 예외를 던지면 그 경로의 씬 로드 처리가 죽는다.
        /// </summary>
        [Test]
        public void null_이나_빈_목록이면_빈_명부다()
        {
            Assert.That(MatchRosterRules.Build(null), Is.Empty);
            Assert.That(MatchRosterRules.Build(new LobbyPlayerInfo[0]), Is.Empty);
        }

        // ─── 원본 보호 ─────────────────────────────────────────────────

        /// <summary>
        /// <b>원본 목록을 건드리지 않는다.</b> 인자로 받는 것은 로비 코디네이터가 계속
        /// 쓰는 목록이다. 그 자리에서 정렬하면 로비 화면의 사람 순서가 바뀐다.
        /// </summary>
        [Test]
        public void 원본_목록의_순서를_바꾸지_않는다()
        {
            var input = new[]
            {
                Player(3, "C", FinalRole.Thief, stableOrder: 2),
                Player(1, "A", FinalRole.Homeowner, stableOrder: 0),
            };

            MatchRosterRules.Build(input);

            Assert.That(input.Select(p => p.DisplayName), Is.EqualTo(new[] { "C", "A" }));
        }

        /// <summary>
        /// <b>받은 목록을 캐스트로 고칠 수 없다.</b> 스냅샷을 전 소비자가 공유하므로
        /// 한 곳이 원소를 갈아끼우면 모두에게 보인다 — 티켓-184 리뷰 지적과 같은 이유다.
        /// </summary>
        [Test]
        public void 받은_명부는_고칠_수_없다()
        {
            var result = MatchRosterRules.Build(new[] { Player(1, "A", FinalRole.Thief, 0) });

            Assert.That(result as MatchParticipant[], Is.Null, "배열로 캐스트되면 원소를 갈아끼울 수 있다");
        }

        /// <summary>
        /// <b><c>DisplayName</c> 은 null 이 아니다.</b> 생성자가 눌러 준다.
        ///
        /// <para>
        /// UI 가 이 값으로 현지화·표시를 하는데 null 이면 그 자리에서 터진다.
        /// 빈칸은 보기 사나워도 화면을 죽이지 않는다. 「UI 가 null 검사를 하지 않아도
        /// 된다」가 이 표면의 약속이라 그것을 여기서 고정한다.
        /// </para>
        /// </summary>
        [Test]
        public void 이름이_null_이면_빈_문자열이_된다()
        {
            var input = new[] { Player(1, null, FinalRole.Thief, stableOrder: 0) };

            var result = MatchRosterRules.Build(input);

            Assert.That(result[0].DisplayName, Is.Not.Null);
            Assert.That(result[0].DisplayName, Is.Empty);
        }
    }
}
