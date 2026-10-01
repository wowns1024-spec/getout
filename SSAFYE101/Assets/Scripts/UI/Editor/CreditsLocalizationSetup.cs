using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>크레딧 문구 표를 생성한다. 이미 편집한 번역은 보존한다.</summary>
    public static class CreditsLocalizationSetup
    {
        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "CreditsShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "Credits";
                AssetDatabase.CreateAsset(shared, root + "CreditsShared.asset");
            }
            string[,] entries =
            {
                { "credits.title", "크레딧", "Credits" },
                { "credits.close", "닫기", "Close" },
                { "credits.models", "모델 출처", "Model credits" },
                { "credits.licenses", "라이선스 전문", "License texts" },
                { "credits.previous", "이전 문서", "Previous" },
                { "credits.next", "다음 문서", "Next" },
                { "credits.copy", "내용 복사", "Copy text" },
                { "credits.retry", "다시 불러오기", "Retry" },
                { "credits.copied", "내용을 복사했습니다. 출처 URL을 브라우저에 붙여 넣을 수 있습니다.", "Text copied. You can paste source URLs into your browser." },
                { "credits.hint", "휠·Page Up/Down 스크롤 · Tab 버튼 이동 · Esc 닫기", "Wheel / Page Up / Page Down to scroll · Tab to navigate · Esc to close" },
                { "credits.error", "문서를 불러오지 못했습니다. 다시 불러오기를 눌러 주세요. 문제가 계속되면 Steam에서 게임 파일 무결성을 확인해 주세요.", "Could not load this document. Select Retry. If the problem persists, verify the game files in Steam." }
            };
            foreach (bool korean in new[] { true, false })
            {
                string path = root + (korean ? "CreditsKo.asset" : "CreditsEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(korean ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }
                for (int i = 0; i < entries.GetLength(0); i++)
                    if (table.GetEntry(entries[i, 0]) == null) table.AddEntry(entries[i, 0], entries[i, korean ? 1 : 2]);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssets();
        }
    }
}
