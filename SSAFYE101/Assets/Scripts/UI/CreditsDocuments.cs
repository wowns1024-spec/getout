using System;
using System.IO;
using System.Security;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>출처와 배포 고지문은 한 원본을 읽는다. 외부 입력으로 파일 경로를 만들지 않는다.</summary>
    internal static class CreditsDocuments
    {
        internal const string ModelsFile = "ModelCredits.txt";
        private static readonly string[] Notices =
        {
            "NotoSansKR-OFL.txt", "BlackHanSans-OFL.txt", "LiberationSans-OFL.txt",
            "JetBrainsMono-OFL.txt", "Roboto-Apache-2.0.txt", "MaterialIcons-Apache-2.0.txt",
            "Lucide-Feather-LICENSE.txt", "NanoSockets-MIT.txt", "websocket-sharp-MIT.txt",
            "NewtonsoftJson-ThirdPartyNotices.txt", "SmartFormat-MIT.txt"
        };

        internal static int Count => Notices.Length;
        internal static string FileName(int index) => index < 0 ? ModelsFile : Notices[index];

        internal static string Text(string key, bool korean)
        {
            var table = Resources.Load<StringTable>(korean ? "UI/CreditsKo" : "UI/CreditsEn");
            return table != null ? table.GetEntry(key)?.LocalizedValue ?? key : key;
        }

        internal static bool TryRead(int index, out string text)
        {
            text = string.Empty;
            if (index < -1 || index >= Count) return false;
            try
            {
                // Steam Windows 배포의 StreamingAssets 일반 파일. 누락 시 빈 화면 대신 재시도를 제공한다.
                text = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "ThirdPartyNotices", FileName(index)));
                return !string.IsNullOrWhiteSpace(text);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
        }
    }
}
