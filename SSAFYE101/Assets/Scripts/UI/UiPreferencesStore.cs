using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>UI 소유 파일만 교체한다. 확정 전 화면 값은 이 파일에 쓰지 않는다.</summary>
    public sealed class UiPreferencesStore
    {
        private readonly string _path;
        public bool FutureVersion { get; private set; }
        public bool Recovered { get; private set; }
        [Serializable] private sealed class Header { public int version; }
        public UiPreferencesStore(string path) => _path = Path.GetFullPath(path);
        public UiPreferencesData Load()
        {
            FutureVersion = Recovered = false;
            if (!File.Exists(_path)) return null;
            try
            {
                if (new FileInfo(_path).Length > 65536) throw new InvalidDataException();
                string json = File.ReadAllText(_path);
                var header = JsonUtility.FromJson<Header>(json);
                if (header == null || header.version <= 0) throw new InvalidDataException();
                var data = JsonUtility.FromJson<UiPreferencesData>(json);
                if (data != null && data.version > 1) { FutureVersion = true; return null; }
                if (data == null || data.version != 1 || string.IsNullOrEmpty(data.quality) ||
                    (data.language != "ko" && data.language != "en") || data.width <= 0 || data.height <= 0 ||
                    !Enum.IsDefined(typeof(FullScreenMode), data.mode)) throw new InvalidDataException();
                return data;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is ArgumentException)
            { Recovered = true; return null; }
        }
        public void Save(UiPreferencesData data)
        {
            if (FutureVersion) throw new InvalidOperationException("더 최신 버전의 설정 파일은 덮어쓰지 않습니다.");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data, true));
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
                // 손상/구버전 원본도 최초 복구 저장 때 별도로 보존한다.
                if (File.Exists(_path)) File.Replace(temporary, _path, Recovered ? _path + "." + Guid.NewGuid().ToString("N") + ".backup" : _path + ".backup");
                else File.Move(temporary, _path);
                Recovered = false;
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
