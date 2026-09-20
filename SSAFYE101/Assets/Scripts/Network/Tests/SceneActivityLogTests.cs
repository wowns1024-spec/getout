using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 씬 활동 로그 한 줄의 모양을 표로 고정한다.
    ///
    /// <para>
    /// <b>이 줄은 사람이 세는 대상이다.</b> 티켓의 완료 조건이 「분모(콜백 횟수)와
    /// 분자(로그 줄 수)가 같다」인데, 줄 모양이 갈리면 세는 쪽이 정규식을 두 벌 들게 된다.
    /// 그래서 머리말(<c>씬 로드</c> · <c>씬 해체</c>)과 칸 이름을 여기서 잠근다.
    /// </para>
    ///
    /// <para>
    /// <b>해체에는 모드 칸이 없다.</b> 유니티가 <c>sceneUnloaded</c> 에 주지 않기 때문이고,
    /// 그것이 사고가 아니라 설계라는 것을 아래 테스트가 못 박는다.
    /// </para>
    /// </summary>
    public class SceneActivityLogTests
    {
        [Test]
        public void 로드는_Single_모드를_그대로_적는다()
        {
            var line = SceneActivityLog.Loaded(
                "Lobby", 1, -7162, LoadSceneMode.Single, MatchPhase.Preparation, true, 847, 3);

            Assert.That(line, Is.EqualTo(
                "씬 로드 — 이름=Lobby 번호=1 모드=Single 국면=Preparation 틱=847 핸들=-7162 씬수=3"));
        }

        [Test]
        public void 로드는_Additive_모드를_그대로_적는다()
        {
            var line = SceneActivityLog.Loaded(
                "Game Main", 2, -7176, LoadSceneMode.Additive, MatchPhase.Intrusion, true, 9242, 3);

            Assert.That(line, Is.EqualTo(
                "씬 로드 — 이름=Game Main 번호=2 모드=Additive 국면=Intrusion 틱=9242 핸들=-7176 씬수=3"));
        }

        // ── 열거형에 없는 모드 ────────────────────────────────────────
        //
        // 2026-09-17 실측: 첫 씬(Bootstrap)의 sceneLoaded 가 2 를 넘겼다 — 창 셋 전부.
        // 이 유니티에는 Single(0)·Additive(1) 뿐이고 우리 코드가 넘긴 값도 아니다.
        // 숫자만 찍으면 읽는 사람이 열거형에서 찾다가 못 찾으므로 꼬리표를 붙인다.

        [Test]
        public void 정의되지_않은_모드는_숫자에_꼬리표를_단다()
        {
            var line = SceneActivityLog.Loaded(
                "Bootstrap", 0, -74, (LoadSceneMode)2, null, false, null, 3);

            Assert.That(line, Does.Contain($"모드=2{SceneActivityLog.UnnamedMode}"));
        }

        // 숫자를 지우고 꼬리표만 남기면 엔진이 무엇을 넘겼는지가 사라진다.
        // 이 칸을 찍는 이유가 그 숫자다.
        [Test]
        public void 정의되지_않은_모드도_숫자를_지우지_않는다()
        {
            var line = SceneActivityLog.Loaded(
                "Bootstrap", 0, -74, (LoadSceneMode)7, null, false, null, 3);

            Assert.That(line, Does.Contain("모드=7"));
            Assert.That(line, Does.Not.Contain("모드=Single"),
                "모르는 값을 아는 값으로 접으면 엔진이 넘긴 것을 지우는 것이다.");
        }

        [Test]
        public void 정의된_모드에는_꼬리표가_없다()
        {
            foreach (var mode in new[] { LoadSceneMode.Single, LoadSceneMode.Additive })
            {
                var line = SceneActivityLog.Loaded("A", 0, 1, mode, null, false, null, 3);

                Assert.That(line, Does.Contain($"모드={mode} "));
                Assert.That(line, Does.Not.Contain(SceneActivityLog.UnnamedMode), line);
            }
        }

        // 두 꼬리표는 뜻이 달라서 상수를 갈라 놓았는데 ★ 글자가 같았다.
        // 글자만 고치면 다음에 누가 한쪽을 되돌려도 아무 데서도 안 걸리므로
        // 「다르다」 자체를 여기서 잠근다 (S15P21E101-451 리뷰 지적 · 465).
        [Test]
        public void 두_꼬리표는_글자가_다르다()
        {
            Assert.That(
                SceneActivityLog.UnnamedMode,
                Is.Not.EqualTo(SceneActivityLog.NamelessScene),
                "이름 없는 씬 표시와 정의 밖 모드 표시가 같은 글자면, " +
                "로그를 그 낱말로 훑을 때 두 줄이 같이 걸립니다. " +
                "모드= 를 안 붙이고도 갈리게 하는 것이 이 글자의 목적입니다.");
        }

        // ★ 한 줄에 둘이 같이 나오는 갈래. 앞 테스트가 씬 이름을 "A" 로 준 덕에
        // 통과하던 자리를 이 갈래가 막는다 — 빈 이름이면 씬 이름 쪽도 꼬리표가 된다.
        [Test]
        public void 빈_이름과_정의_밖_모드가_한_줄에_와도_서로_안_걸린다()
        {
            var line = SceneActivityLog.Loaded(
                string.Empty, -1, -8222, (LoadSceneMode)7, null, false, null, 3);

            Assert.That(line, Does.Contain($"이름={SceneActivityLog.NamelessScene}"), line);
            Assert.That(line, Does.Contain($"모드=7{SceneActivityLog.UnnamedMode}"), line);

            // 둘을 각각의 낱말로 세었을 때 하나씩만 잡혀야 한다.
            Assert.That(Occurrences(line, SceneActivityLog.NamelessScene), Is.EqualTo(1), line);
            Assert.That(Occurrences(line, SceneActivityLog.UnnamedMode), Is.EqualTo(1), line);
        }

        private static int Occurrences(string text, string token)
        {
            var count = 0;

            for (var i = text.IndexOf(token, System.StringComparison.Ordinal);
                 i >= 0;
                 i = text.IndexOf(token, i + token.Length, System.StringComparison.Ordinal))
            {
                count++;
            }

            return count;
        }

        [Test]
        public void 해체는_모드_칸이_없다()
        {
            var line = SceneActivityLog.Unloaded("Lobby", 1, -7162, MatchPhase.Preparation, true, 847, 3);

            Assert.That(line, Is.EqualTo(
                "씬 해체 — 이름=Lobby 번호=1 국면=Preparation 틱=847 핸들=-7162 씬수=3"));
            Assert.That(line, Does.Not.Contain("모드"),
                "해체에는 유니티가 모드를 주지 않는다. 칸이 생겼다면 없는 값을 지어낸 것이다.");
        }

        // ── 씬수 칸 ───────────────────────────────────────────────────
        //
        // ★ 같은 타입(int) 인자가 셋이라 자리가 바뀌어도 컴파일된다 —
        //   번호·핸들·씬수. 로그에는 그럴듯한 숫자가 찍히고 읽는 사람이 핸들을 씬수로 읽는다.
        //   그래서 셋을 서로 다른 값으로 주고 칸마다 값을 따로 확인한다 (S15P21E101-467).

        [Test]
        public void 로드의_세_숫자가_제_칸에_들어간다()
        {
            var line = SceneActivityLog.Loaded(
                "Game Main", 2, -8222, LoadSceneMode.Additive, MatchPhase.Intrusion, true, 9242, 3);

            Assert.That(line, Does.Contain("번호=2 "), line);
            Assert.That(line, Does.Contain("핸들=-8222 "), line);
            Assert.That(line, Does.Contain("씬수=3"), line);
        }

        [Test]
        public void 해체의_세_숫자가_제_칸에_들어간다()
        {
            var line = SceneActivityLog.Unloaded(
                "Game Main", 2, -8222, MatchPhase.Ended, true, 9242, 3);

            Assert.That(line, Does.Contain("번호=2 "), line);
            Assert.That(line, Does.Contain("핸들=-8222 "), line);
            Assert.That(line, Does.Contain("씬수=3"), line);
        }

        // 자리를 같게 두면 로그를 훑을 때 눈이 같은 위치를 본다. 이 테스트가 보는 것은 자리뿐이다.
        //
        // ⚠️ 칸 이름이 같다고 뜻까지 같지는 않다. 실측에서 갈렸다 (S15P21E101-467) —
        //    로드는 씬이 들어온 뒤를, 해체는 씬이 빠지기 전을 잰다(내려가는 씬을 아직 센다).
        //    그래서 두 줄의 씬수를 빼서 증감으로 읽으면 안 된다.
        //    이 함수들은 받은 값을 적을 뿐이라 그 시점 차이는 여기서 못 잡는다 —
        //    부르는 쪽(NetworkServices) 주석이 그 자리다.
        [Test]
        public void 씬수는_두_줄에서_같은_자리에_온다()
        {
            var loaded = SceneActivityLog.Loaded(
                "A", 0, 1, LoadSceneMode.Single, MatchPhase.Preparation, true, 0, 4);
            var unloaded = SceneActivityLog.Unloaded("A", 0, 1, MatchPhase.Preparation, true, 0, 4);

            Assert.That(loaded, Does.EndWith("씬수=4"), loaded);
            Assert.That(unloaded, Does.EndWith("씬수=4"), unloaded);
        }

        // 씬 활동 줄의 「씬수」는 전환 시작 줄의 「싣는씬개수」와 다른 것을 센다
        // (저쪽은 Fusion 이 세션에 싣는 씬의 개수다). 이름을 갈라 놨는데,
        // ★ 한쪽이 다른 쪽의 부분 문자열이면 로그를 그 낱말로 훑을 때 둘이 같이 잡혀
        //   가른 뜻이 없어진다. 그 겹침을 값으로 막는다 (S15P21E101-467).
        [Test]
        public void 씬수_칸은_전환시작_칸이름에_안_묻힌다()
        {
            const string 활동칸 = "씬수=";
            const string 전환칸 = "싣는씬개수=";

            Assert.That(전환칸, Does.Not.Contain(활동칸),
                "전환 시작 줄의 칸 이름이 씬 활동 줄의 칸 이름을 품으면 " +
                "로그를 '씬수=' 로 훑을 때 두 줄이 같이 잡힌다.");

            var loaded = SceneActivityLog.Loaded(
                "A", 0, 1, LoadSceneMode.Single, MatchPhase.Preparation, true, 0, 4);

            Assert.That(loaded, Does.Not.Contain(전환칸), loaded);
        }

        // ── 국면 세 상태 ──────────────────────────────────────────────
        //
        // 「지금 물어본 값」·「마지막으로 본 값」·「한 번도 못 본 값」이 서로 다른 줄이어야 한다.
        // 가운데를 「없음」으로 접으면 경기가 끝난 판과 경기가 없던 판이 같아진다.

        [Test]
        public void 국면을_한_번도_못_봤으면_없음이다()
        {
            var line = SceneActivityLog.Loaded(
                "Lobby", 1, -7162, LoadSceneMode.Single, null, false, null, 3);

            Assert.That(line, Does.Contain($"국면={SceneActivityLog.NoPhase}"));
            Assert.That(line, Does.Not.Contain("국면=Preparation"),
                "경기가 없을 때 Preparation 을 찍으면 없는 경기를 있었다고 적는 것이다.");
        }

        // 파티 복귀의 로비 씬 줄이 늘 이 경우다 — 경기 백엔드를 놓은 뒤에 씬이 전파된다.
        // 2026-09-17 실측에서 나온 줄이다 (「씬 해체 — Lobby … 국면=Ended(마지막) 틱=14995」).
        [Test]
        public void 지금_못_물으면_마지막_값에_꼬리표를_단다()
        {
            var line = SceneActivityLog.Unloaded("Lobby", 1, -113914, MatchPhase.Ended, false, 14995, 3);

            Assert.That(line, Does.Contain($"국면=Ended{SceneActivityLog.StalePhaseMark}"));
        }

        [Test]
        public void 지금_물어본_국면에는_꼬리표가_없다()
        {
            var line = SceneActivityLog.Unloaded("Game Main", 2, -7176, MatchPhase.Ended, true, 22288, 3);

            Assert.That(line, Does.Contain("국면=Ended "));
            Assert.That(line, Does.Not.Contain(SceneActivityLog.StalePhaseMark),
                "지금 읽은 값에 「마지막」을 붙이면 살아 있는 경기를 끝난 것처럼 읽게 한다.");
        }

        // ── 틱 ────────────────────────────────────────────────────────

        // 0 은 유효한 틱이다. 러너가 없을 때 0 을 찍으면 세션 밖 씬 활동과
        // 세션이 막 선 첫 틱의 씬 활동이 같은 줄이 된다.
        [Test]
        public void 틱을_못_물으면_없음이다()
        {
            var line = SceneActivityLog.Loaded(
                "Bootstrap", 0, 5, LoadSceneMode.Single, null, false, null, 3);

            Assert.That(line, Does.Contain($"틱={SceneActivityLog.NoTick}"));
        }

        [Test]
        public void 틱_0_은_없음과_다른_줄이_된다()
        {
            var 없음 = SceneActivityLog.Loaded("A", 0, 1, LoadSceneMode.Single, null, false, null, 3);
            var 영 = SceneActivityLog.Loaded("A", 0, 1, LoadSceneMode.Single, null, false, 0, 3);

            Assert.That(영, Does.Contain("틱=0"));
            Assert.That(없음, Is.Not.EqualTo(영),
                "세션이 없는 것과 틱 0 은 다른 사실이다.");
        }

        // ── 나머지 ────────────────────────────────────────────────────

        // 러너가 만드는 씬이 이 모양이다 — 이름이 비고 번호가 -1 이다.
        // 실측에서 실제로 나왔다 (2026-09-17 팀 판, 「해체 — 러너 씬(#-1)」).
        [Test]
        public void 이름이_비면_표시로_바꾼다()
        {
            var line = SceneActivityLog.Unloaded(string.Empty, -1, 12345, MatchPhase.Ended, false, 22288, 3);

            Assert.That(line, Does.Contain($"이름={SceneActivityLog.NamelessScene}"));
            Assert.That(line, Does.Not.Contain("이름= "),
                "빈 이름을 그대로 두면 칸이 빠진 것처럼 보인다.");
        }

        [Test]
        public void 이름이_null_이어도_던지지_않는다()
        {
            Assert.That(
                () => SceneActivityLog.Loaded(null, 0, 1, LoadSceneMode.Single, MatchPhase.Preparation, true, 0, 3),
                Throws.Nothing,
                "로그를 만들다 던지면 그 예외가 씬 콜백 사슬을 끊는다.");
        }

        // 머리말은 세는 쪽이 정규식으로 잡는 자리다. 둘이 서로의 접두사가 되면 안 된다 —
        // 「씬 로드」로 세면서 「씬 로드 완료」 같은 줄이 생기면 분자가 조용히 부풀어 오른다.
        [Test]
        public void 두_머리말은_서로의_접두사가_아니다()
        {
            var loaded = SceneActivityLog.Loaded("A", 0, 1, LoadSceneMode.Single, MatchPhase.Preparation, true, 0, 3);
            var unloaded = SceneActivityLog.Unloaded("A", 0, 1, MatchPhase.Preparation, true, 0, 3);

            Assert.That(loaded.StartsWith("씬 로드 —"), Is.True);
            Assert.That(unloaded.StartsWith("씬 해체 —"), Is.True);
            Assert.That(unloaded.StartsWith("씬 로드"), Is.False);
        }

        // 구간 표시가 활동 줄로 세어지면 분자가 조용히 부풀어 오른다.
        // 세는 쪽은 「씬 로드 —」·「씬 해체 —」로 잡으므로 그 둘에 안 걸려야 한다.
        [Test]
        public void 구간_표시는_활동_줄로_세어지지_않는다()
        {
            foreach (var mark in new[] { SceneActivityLog.Started(), SceneActivityLog.Stopped() })
            {
                // ★ StartsWith 가 아니라 Contains 다. 세는 쪽이 그렇게 센다 —
                // 실제 로그 줄 앞에는 날짜·스레드가 붙어서 머리말이 줄 맨 앞에 오지 않는다.
                // StartsWith 로 잠그면 문구 가운데에 「씬 로드 —」가 들어가는 날을 못 잡는다
                // (2026-09-19 실제로 끼워 넣어 보니 통과했다).
                Assert.That(mark, Does.Not.Contain("씬 로드 —"), mark);
                Assert.That(mark, Does.Not.Contain("씬 해체 —"), mark);
            }
        }

        [Test]
        public void 구간_표시_둘은_서로_다르다()
        {
            Assert.That(SceneActivityLog.Started(), Is.Not.EqualTo(SceneActivityLog.Stopped()),
                "시작과 끝이 같은 줄이면 구간을 못 가른다.");
        }
    }
}
