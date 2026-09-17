using System;
using System.Collections.Generic;
using System.Reflection;
using GetOut.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// C6 공급값 → 문구 매핑의 오프라인 검사. <b>Play 모드도 네트워크도 필요 없다</b> —
    /// 열거형과 문구 표만 본다.
    ///
    /// <para>
    /// <b>무엇을 막는 검사인가.</b> 매핑이 빠지면 예외가 나지 않고 <b>화면의 그 줄이 비어 있을 뿐</b>이다.
    /// 결과 화면은 경기당 한 번 나와서 오래 머무는 화면이라, 빈 줄이 오래 눈에 띄지 않는다.
    /// 그래서 「열거형 값마다 키가 있는가」와 「그 키가 한영 표에 다 있는가」를 코드로 묶어 둔다.
    /// </para>
    ///
    /// <para>
    /// <b>매핑 함수를 공개로 열지 않는다.</b> 순수 함수라 열어도 되지만, 열면 화면 밖에서
    /// 결과 문구를 만들어 쓰는 길이 생긴다 — 문구가 두 곳에서 정해지는 시작이 그것이다.
    /// 검사만 리플렉션으로 들어간다.
    /// </para>
    /// </summary>
    public static class ResultMappingCheck
    {
        private static int _checks;

        [MenuItem("GetOut/검사/결과 화면 문구 매핑")]
        public static void RunMenu() => Run();

        /// <summary>배치 진입점. 실패하면 0 이 아닌 코드로 끝난다.</summary>
        public static void RunBatch()
        {
            try
            {
                Run();
            }
            catch (Exception error)
            {
                Debug.LogError("[UI-RESULT MAP] " + error.Message);
                if (Application.isBatchMode) { EditorApplication.Exit(1); }
                throw;
            }
            if (Application.isBatchMode) { EditorApplication.Exit(0); }
        }

        private static void Run()
        {
            _checks = 0;
            ResultScreenLocalizationSetup.Prepare();

            var ko = Resources.Load<StringTable>(ResultScreenTextKeys.KoTable);
            var en = Resources.Load<StringTable>(ResultScreenTextKeys.EnTable);
            Check(ko != null, "한국어 표 로드");
            Check(en != null, "영어 표 로드");

            var source = typeof(NetworkResultScreenSource);
            var reasonKey = Method(source, "ReasonKey");
            var outcomeKey = Method(source, "OutcomeKey");

            // 1. 종료 이유 — None 을 뺀 전부에 문구가 있어야 한다. None 은 게시가 거절하므로 비어 있는 것이 맞다.
            foreach (MatchEndReason reason in Enum.GetValues(typeof(MatchEndReason)))
            {
                string key = (string)reasonKey.Invoke(null, new object[] { reason });
                bool expected = reason != MatchEndReason.None;
                Check(expected == (key.Length > 0), "종료 이유 매핑: " + reason);
                if (expected) { Entries(ko, en, key, "종료 이유 " + reason); }
            }

            // 2. 개인 결과 — Undetermined 를 뺀 전부. 미확정은 게시되지 않는다.
            foreach (PersonalOutcome outcome in Enum.GetValues(typeof(PersonalOutcome)))
            {
                string key = (string)outcomeKey.Invoke(null, new object[] { outcome });
                bool expected = outcome != PersonalOutcome.Undetermined;
                Check(expected == (key.Length > 0), "개인 결과 매핑: " + outcome);
                if (expected) { Entries(ko, en, key, "개인 결과 " + outcome); }
            }

            // 2-b. 반출 여부 — 두 갈래 다 문구가 있어야 한다. 한쪽이 비면 이유 줄이
            //      「· 모든 도둑의 결과가 확정되었습니다」처럼 앞이 잘린 채 나온다.
            Entries(ko, en, ResultScreenTextKeys.ExtractionDone, "반출됨");
            Entries(ko, en, ResultScreenTextKeys.ExtractionNone, "반출 안 됨");

            // 3. 승패·집주인 개인 결과 — 두 갈래 다 문구가 있어야 한다.
            Entries(ko, en, ResultScreenTextKeys.OutcomeHomeownerWin, "승패 집주인 승리");
            Entries(ko, en, ResultScreenTextKeys.OutcomeHomeownerLose, "승패 집주인 패배");
            Entries(ko, en, ResultScreenTextKeys.PersonalHomeownerWin, "집주인 개인 승리");
            Entries(ko, en, ResultScreenTextKeys.PersonalHomeownerLose, "집주인 개인 패배");

            // 4. 선언된 키 전부가 한영 표에 있는가. 표 이름 상수 둘은 키가 아니라 제외한다.
            foreach (var field in typeof(ResultScreenTextKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(string)) { continue; }
                string value = (string)field.GetValue(null);
                if (!value.StartsWith("result.", StringComparison.Ordinal)) { continue; }
                Entries(ko, en, value, "선언 키 " + field.Name);
            }

            // 5. 같은 키를 두 값이 쓰고 있지 않은가 — 승패와 개인 결과가 같은 줄을 쓰면 화면에서 구분이 사라진다.
            var seen = new HashSet<string>();
            foreach (var key in new[]
            {
                ResultScreenTextKeys.OutcomeHomeownerWin, ResultScreenTextKeys.OutcomeHomeownerLose,
                ResultScreenTextKeys.ExtractionDone, ResultScreenTextKeys.ExtractionNone,
                ResultScreenTextKeys.ReasonEscapeRoutesExhausted, ResultScreenTextKeys.ReasonAllThievesRestrained,
                ResultScreenTextKeys.ReasonAllOutcomesSettled, ResultScreenTextKeys.ReasonPoliceArrived,
                ResultScreenTextKeys.PersonalVictory, ResultScreenTextKeys.PersonalEscaped,
                ResultScreenTextKeys.PersonalArrested, ResultScreenTextKeys.PersonalDisconnected,
            })
            {
                Check(seen.Add(key), "키 중복 없음: " + key);
            }

            Debug.Log($"[UI-RESULT MAP] 통과 {_checks}건");
        }

        private static MethodInfo Method(Type type, string name)
        {
            var method = type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
            if (method == null) { throw new InvalidOperationException("매핑 함수를 찾지 못했다: " + name); }
            return method;
        }

        /// <summary>키가 한영 양쪽에 있고 문구가 비어 있지 않은가.</summary>
        private static void Entries(StringTable ko, StringTable en, string key, string name)
        {
            Check(!string.IsNullOrEmpty(ko?.GetEntry(key)?.LocalizedValue), "한국어 문구: " + name);
            Check(!string.IsNullOrEmpty(en?.GetEntry(key)?.LocalizedValue), "영어 문구: " + name);
        }

        private static void Check(bool value, string name)
        {
            if (!value) { throw new InvalidOperationException(name); }
            _checks++;
        }
    }
}
