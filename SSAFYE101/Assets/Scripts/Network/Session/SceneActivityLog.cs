using System;
using UnityEngine.SceneManagement;

namespace GetOut.Network
{
    /// <summary>
    /// 씬 로드·해체 한 건을 제품 로그 한 줄로 만든다. 상태를 들고 있지 않은 순수 함수다.
    ///
    /// <para>
    /// <b>줄을 만드는 일을 여기로 뺀 이유는 표를 그리기 위해서다.</b> 이 계산이
    /// <see cref="NetworkServices"/> 안에 있으면 씬을 실제로 열지 않고는 확인할 수 없고,
    /// 그러면 「로드일 때와 해체일 때가 같은 모양인가」를 눈으로 대조하게 된다.
    /// <see cref="MatchPhaseRules"/> 를 뺀 것과 같은 이유다.
    /// </para>
    ///
    /// <para>
    /// <b>로드와 해체를 한 함수로 합치지 않는다.</b> 유니티의
    /// <see cref="SceneManager.sceneUnloaded"/> 는 <see cref="LoadSceneMode"/> 를 주지 않는다 —
    /// 합치면 해체에 넘길 모드가 없어서 「없는 값」을 지어내거나 의미 없는 기본값을
    /// 흘려보내게 된다. <b>함수를 둘로 두면 그 자리가 타입으로 막힌다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>모르는 열거값에 던지지 않는다.</b> <see cref="MatchPhaseRules.ResolveByTime"/> 쪽은
    /// 전이표가 조용히 틀리는 것을 막으려고 던지지만, 여기는 로그다 —
    /// <b>로그를 만들다 예외가 나면 그 예외가 씬 콜백 사슬을 끊는다.</b> 뒤에 걸린
    /// 다른 구독자가 같이 죽으므로, 모르는 값은 그대로 찍고 넘어간다.
    /// </para>
    ///
    /// <para>
    /// ★ <b>실제로 모르는 값이 온다.</b> 2026-09-17 실측에서 첫 씬(Bootstrap)의
    /// <see cref="SceneManager.sceneLoaded"/> 가 <c>2</c> 를 넘겼다 — 창 셋 전부에서.
    /// 이 유니티(6000.3.22f1)의 <see cref="LoadSceneMode"/> 에는
    /// <see cref="LoadSceneMode.Single"/>(0) 과 <see cref="LoadSceneMode.Additive"/>(1) 뿐이고,
    /// 에디터와 빌드 양쪽의 <c>UnityEngine.CoreModule.dll</c> 을 훑어 확인했다.
    /// 우리 코드가 넘긴 값도 아니다(저장소 전체에서 Single·Additive 만 쓴다).
    /// <b>그래서 숫자만 찍지 않고 이름이 없다는 것을 같이 적는다</b> —
    /// <c>모드=2</c> 만 보면 읽는 사람이 열거형에서 찾다가 못 찾는다.
    /// <b>그 값을 조사한 것과 출처는 <c>Mode</c> 도우미 주석에 있다.</b>
    /// </para>
    /// </summary>
    public static class SceneActivityLog
    {
        /// <summary>이름이 빈 씬을 찍을 때 쓰는 표시. 러너가 만드는 씬이 그렇다(번호 -1).</summary>
        public const string NamelessScene = "(이름없음)";

        /// <summary>
        /// 열거형에 없는 <see cref="LoadSceneMode"/> 값에 붙는 꼬리표. 숫자 뒤에 온다.
        ///
        /// <para>
        /// ★ <b><see cref="NamelessScene"/> 과 글자가 달라야 한다.</b> 전에는 둘 다
        /// <c>(이름없음)</c> 이었다 — 뜻이 달라서 상수는 갈라 놓고 글자를 안 갈랐다.
        /// 그러면 <b>로그를 그 낱말로 훑을 때 이름 없는 씬 줄과 이 줄이 같이 걸린다.</b>
        /// <c>모드=</c> 를 안 붙이고도 갈리게 하는 것이 이 글자의 목적이다
        /// (S15P21E101-451 리뷰 지적 · S15P21E101-465).
        /// </para>
        ///
        /// <para>
        /// 두 상수가 다시 같아지는 것은 <b>테스트가 값으로 막는다</b> —
        /// 글자만 고치면 다음에 누가 한쪽을 되돌려도 아무 데서도 안 걸린다.
        /// </para>
        /// </summary>
        public const string UnnamedMode = "(정의없음)";

        /// <summary>경기 국면을 한 번도 본 적이 없을 때 찍는 표시. 로비·부트스트랩이 그렇다.</summary>
        public const string NoPhase = "없음";

        /// <summary>틱을 물어볼 수 없을 때 찍는 표시. 러너가 없으면 그렇다.</summary>
        public const string NoTick = "없음";

        /// <summary>
        /// 지금 물어본 값이 아니라 <b>마지막으로 본 값</b>이라는 꼬리표.
        ///
        /// <para>
        /// <b>파티 복귀의 로비 씬 줄이 이 경우다.</b> 경기가 끝나고 백엔드가 이미 놓인
        /// 뒤에 그 씬 활동이 일어나므로 그 순간에는 국면을 못 묻는다. 그렇다고
        /// 「없음」으로 적으면 <b>경기가 없었던 것처럼 읽힌다</b> — 정작 가장 알고 싶은
        /// 줄이 그 줄이다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>게임 씬이 내려가는 자리가 아니다.</b> Fusion 은 씬을 Additive 로 연 뒤
        /// 곧바로 <c>SceneManager.MergeScenes</c> 로 러너 씬에 합친다 — 그래서 이름
        /// 붙은 게임 씬의 해체는 <b>경기가 끝날 때가 아니라 시작하고 200ms 안</b>에
        /// 일어난다. 2026-09-17 실측(3인 두 판)에서 로드와 해체가 187ms 간격이었다.
        /// 그 두 줄은 아직 경기 전이라 국면이 없거나 앞 경기의 값이다.
        /// </para>
        /// </summary>
        public const string StalePhaseMark = "(마지막)";

        /// <summary>
        /// 씬이 열렸다. <paramref name="mode"/> 는 유니티가 주는 값 그대로 받는다 —
        /// 거르지도 바꾸지도 않고, 열거형에 없는 값이면 숫자에
        /// <see cref="UnnamedMode"/> 를 붙여 적는다.
        /// </summary>
        /// <param name="phase">
        /// 경기 국면. <b><c>null</c> 은 「한 번도 본 적이 없다」는 뜻이다.</b>
        /// <see cref="NetworkServices.CurrentMatchPhase"/> 는 경기 백엔드가 없을 때도
        /// <see cref="MatchPhase.Preparation"/> 을 돌려주므로 그대로 넘기면 안 된다 —
        /// 로비 줄에 「준비 국면」이 적히고, 읽는 사람은 경기가 있었다고 믿는다.
        /// </param>
        /// <param name="phaseObservedNow">
        /// <b>지금 물어서 얻은 값인가.</b> 거짓이면 <see cref="StalePhaseMark"/> 꼬리표가 붙는다.
        ///
        /// <para>
        /// ⚠️ <b>확실하지 않으면 거짓을 넘긴다.</b> 죽은 경기의 옛값에 참을 넘기면
        /// <b>끝난 경기가 살아 있는 것처럼 찍힌다</b> — 이 함수가 막으려는 오독이 그것이다.
        /// 경기가 끝난 뒤의 씬 활동(파티 복귀의 로비 재로드, 이어 도는 둘째 경기의
        /// 게임 씬 로드)은 언제나 거짓이다.
        /// </para>
        /// </param>
        /// <param name="tick">틱. <b><c>null</c> 은 「러너가 없다」는 뜻이다.</b> 0 은 유효한 틱이라 0 으로 채우면 안 된다.</param>
        /// <param name="sceneCount">
        /// <b>부르는 쪽이 읽은, 그때 열려 있는 씬의 수.</b> 로드 알림에서는 방금 열린 씬이
        /// 이 값에 들어 있다(<c>isLoaded</c> 도 참). 실측으로 확인했다 (S15P21E101-467).
        ///
        /// <para>
        /// <b>⚠️ <see cref="Unloaded"/> 의 같은 칸과 뜻이 같지 않다.</b> 칸 이름은 같은데
        /// 재는 시점이 다르다 — 이쪽은 씬이 <b>들어온 뒤</b>, 저쪽은 씬이 <b>빠지기 전</b>이다.
        /// 그래서 <b>두 줄의 씬수를 빼서 증감으로 읽으면 안 된다.</b> 실측 로그에서
        /// 로비 로드가 <c>씬수=1</c>, 곧이은 로비 해체가 <c>씬수=2</c> 로 찍혔는데
        /// 씬이 는 것이 아니라 해체 쪽이 내려가는 씬을 아직 세고 있는 것이다.
        /// </para>
        /// </param>
        public static string Loaded(
            string sceneName, int buildIndex, int sceneHandle,
            LoadSceneMode mode, MatchPhase? phase, bool phaseObservedNow, int? tick, int sceneCount)
            => $"씬 로드 — 이름={Name(sceneName)} 번호={buildIndex} 모드={Mode(mode)} " +
               $"국면={Phase(phase, phaseObservedNow)} 틱={Tick(tick)} 핸들={sceneHandle} 씬수={sceneCount}";

        /// <summary>
        /// 씬이 내려갔다. <b>모드 칸이 없다</b> — 유니티가 해체에는 주지 않는다.
        /// 없는 칸을 비워 두지 않고 아예 안 적는 쪽을 골랐다. 빈 칸은 「모드가 없다」와
        /// 「모드를 못 읽었다」를 가르지 못한다.
        /// </summary>
        /// <param name="phase">경기 국면. <c>null</c> 은 「한 번도 본 적이 없다」 — <see cref="Loaded"/> 와 같다.</param>
        /// <param name="phaseObservedNow">
        /// 지금 물어서 얻은 값인가. <b>경기가 끝난 뒤의 해체는 언제나 거짓이다</b> —
        /// 경기 백엔드가 이미 놓여 그 순간에는 물어볼 곳이 없다.
        /// </param>
        /// <param name="tick">틱. <c>null</c> 은 「러너가 없다」 — <see cref="Loaded"/> 와 같다.</param>
        /// <param name="sceneCount">
        /// <b>부르는 쪽이 읽은, 그때 열려 있는 씬의 수.</b>
        ///
        /// <para>
        /// ★ <b>이 값은 내려가는 그 씬을 아직 세고 있다</b> — 「이미 뺀 수」가 아니다.
        /// 유니티 문서가 답하지 않는 자리라 실측으로 정했다 (S15P21E101-467).
        /// <b>숫자만으로는 갈리지 않았다</b> — 씬이 하나뿐인 전환에서는 「아직 있다」와
        /// 「들어오는 것이 이미 들어왔다」가 같은 값을 낸다. 그래서 콜백 안에서
        /// <c>SceneManager</c> 목록을 이름·핸들까지 열거해 내려가는 씬의 핸들이
        /// 그 안에 있는지를 보고 갈랐다. 자세한 것은 부르는 쪽 주석에 있다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ <see cref="Loaded"/> 의 같은 칸과 뜻이 같지 않다.</b> 저쪽은 씬이 들어온 뒤를,
        /// 이쪽은 씬이 빠지기 전을 잰다. 두 줄의 값을 빼서 증감으로 읽으면 안 된다.
        /// </para>
        ///
        /// <para>
        /// <b>전환 시작 줄의 <c>싣는씬개수</c> 와도 다르다.</b> 그 값은 Fusion 이 이 세션에
        /// 싣는 씬의 개수라서 세는 대상 자체가 다르다. 그래서 칸 이름을 갈라 두었다 —
        /// 같은 이름이면 두 줄의 숫자를 나란히 놓고 증감으로 읽게 된다 (S15P21E101-467).
        /// </para>
        /// </param>
        public static string Unloaded(
            string sceneName, int buildIndex, int sceneHandle,
            MatchPhase? phase, bool phaseObservedNow, int? tick, int sceneCount)
            => $"씬 해체 — 이름={Name(sceneName)} 번호={buildIndex} " +
               $"국면={Phase(phase, phaseObservedNow)} 틱={Tick(tick)} 핸들={sceneHandle} 씬수={sceneCount}";

        /// <summary>
        /// 기록을 시작했다 — 이 줄 <b>뒤부터</b> 씬 활동이 남는다.
        ///
        /// <para>
        /// <b>구간을 짐작하지 않게 하려고 찍는다.</b> 이 로그와 검증용 계측 도구는
        /// 설치·해체 시점이 서로 다르고, 특히 종료할 때 둘 중 누가 먼저 죽는지
        /// 유니티가 보장하지 않는다. 구간이 글로 남아 있지 않으면 세는 쪽이
        /// <b>「몇 건 차이가 나는 게 정상인가」를 매번 다시 추정</b>하게 된다.
        /// </para>
        ///
        /// <para>
        /// <b>머리말이 씬 활동 줄과 겹치지 않는다.</b> 「씬 로드 —」·「씬 해체 —」로
        /// 세는 정규식에 이 줄이 걸리면 분자가 조용히 부풀어 오른다.
        /// </para>
        /// </summary>
        public static string Started() => "씬 활동 기록 시작 — 이 줄 뒤부터 로드·해체가 남는다";

        /// <summary>기록을 멈췄다 — 이 줄 <b>뒤의</b> 씬 활동은 이 로그에 없다. 이유는 <see cref="Started"/> 에 있다.</summary>
        public static string Stopped() => "씬 활동 기록 종료 — 이 줄 뒤의 로드·해체는 남지 않는다";

        /// <summary>
        /// 빈 이름을 눈에 보이는 표시로 바꾼다.
        /// <b>그대로 두면 「이름= 번호=-1」 이 되어 칸이 빠진 것처럼 보인다.</b>
        /// </summary>
        private static string Name(string sceneName)
            => string.IsNullOrEmpty(sceneName) ? NamelessScene : sceneName;

        /// <summary>
        /// 모드 칸. 열거형에 있는 값은 이름으로, 없는 값은 <b>숫자 + 꼬리표</b>로 적는다.
        ///
        /// <code>
        /// Single      Single
        /// Additive    Additive
        /// (그 밖)      2(이름없음)
        /// </code>
        ///
        /// <para>
        /// <b>거르지 않는다.</b> 모르는 값을 <see cref="LoadSceneMode.Single"/> 로 접거나
        /// 던져서 없애면, 엔진이 무엇을 넘겼는지가 로그에서 영영 사라진다 —
        /// 이 칸을 찍는 이유가 그것이다. 꼬리표는 <b>숫자를 지우지 않고 덧붙인다.</b>
        /// </para>
        ///
        /// <para>
        /// <c>ToString()</c> 은 열거형에 없는 값에 이미 숫자를 돌려준다. 그래서
        /// <see cref="Enum.IsDefined"/> 로 가르는 것은 <b>꼬리표를 붙일지</b>만 정한다.
        /// </para>
        ///
        /// <para>
        /// <b>찾아본 것 — 공식 문서에는 답이 없다.</b> Unity 스크립팅 레퍼런스의
        /// <see cref="LoadSceneMode"/> 에는 Single·Additive 둘뿐이고 숫자 값도 안 적혀 있다.
        /// 같은 증상을 신고한 스레드에서 한 사용자가 네이티브 코드를 읽어 적은 표가 아래다.
        /// </para>
        ///
        /// <code>
        /// 0  Single
        /// 1  Additive
        /// 2  Single 비슷하되 추가 콜백과 게임 매니저 조작이 따른다   &lt;- 우리가 보는 값
        /// 3  Preload manager, load scene editor
        /// 4  Preload manager, load scene editor
        /// 5  Additive
        /// 6  Additive
        ///
        /// 콜백은 mode &lt;= 2 || mode == 4 일 때만 불린다 -- 그래서 0·1·2·4 만 새어 나온다
        /// </code>
        ///
        /// <para>
        /// 관측과 앞뒤가 맞는다. 그 스레드는 <b>에디터 재생</b>의 첫 씬에서 4 를 받았고
        /// 우리는 <b>빌드된 플레이어</b>의 첫 씬에서 2 를 받는다 — 둘 다 「시작할 때의 첫 씬」이고
        /// 띄운 주체만 다르다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>그래도 이 표를 믿고 접지 않는다.</b> Unity 공식 답변이 아니라
        /// 커뮤니티 한 사람의 역공학이고, 그 스레드에 Unity 쪽 답변은 없다.
        /// 기준도 Unity 2020 LTS 라 우리 6000.3 에서 같은 번호인지 확인된 바 없다.
        /// <b>남의 역공학에 우리 로그를 걸지 않는다</b> — 숫자를 그대로 남기고
        /// 이름이 없다는 것만 적는 지금 방식이 이 자료를 보고 나서도 맞다.
        /// 이 표는 다음 사람이 같은 검색을 다시 하지 않게 적어 둔 것이다.
        /// </para>
        ///
        /// <para>
        /// 출처 (2026-09-17 확인)
        /// <br/>discussions.unity.com/t/scenemanager-sceneloaded-reports-a-loadscenemode-that-doesnt-exist/877403
        /// <br/>docs.unity3d.com/ScriptReference/SceneManagement.LoadSceneMode.html
        /// </para>
        /// </summary>
        private static string Mode(LoadSceneMode mode)
            => Enum.IsDefined(typeof(LoadSceneMode), mode)
                ? mode.ToString()
                : (int)mode + UnnamedMode;

        /// <summary>
        /// 국면 칸. 세 상태를 가른다.
        ///
        /// <code>
        /// 지금 물어봤다        Intrusion
        /// 지금은 못 묻고 옛값   Ended(마지막)
        /// 한 번도 못 봤다      없음
        /// </code>
        ///
        /// <b>가운데를 「없음」으로 접으면 안 된다.</b> 파티 복귀의 로비 씬 줄이 늘 그
        /// 경우인데, 그러면 경기가 끝난 판과 경기가 없던 판이 같은 줄이 된다.
        /// </summary>
        private static string Phase(MatchPhase? phase, bool observedNow)
        {
            if (phase.HasValue == false) { return NoPhase; }

            return observedNow ? phase.Value.ToString() : phase.Value + StalePhaseMark;
        }

        /// <summary>
        /// 틱 칸. 러너가 없으면 <see cref="NoTick"/> 이다.
        ///
        /// <para>
        /// <b>0 으로 접지 않는다.</b> 0 은 유효한 틱이라, 세션이 없을 때와 세션이 막 선
        /// 첫 틱이 같은 줄이 된다 — 이 로그가 가르려는 것이 바로 그 구간이다.
        /// </para>
        /// </summary>
        private static string Tick(int? tick)
            => tick.HasValue ? tick.Value.ToString() : NoTick;
    }
}
