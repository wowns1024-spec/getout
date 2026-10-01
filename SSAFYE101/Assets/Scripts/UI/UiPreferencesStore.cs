using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GetOut.Core;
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
                Sanitize(data);
                return data;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is ArgumentException)
            { Recovered = true; return null; }
        }
        /// <summary>
        /// 음량만 따로 거른다. <b>음량 한 줄 때문에 파일 전체를 버리지 않는다</b> —
        /// 버리면 해상도·언어까지 같이 잃고 사용자는 「설정이 통째로 날아갔다」로 겪는다.
        ///
        /// <para>
        /// 모르는 채널 이름·범위 밖 값·중복은 <b>조용히 빼고 나머지를 살린다.</b> 빠진 채널은
        /// 저장된 적이 없는 것과 같게 다뤄져 기본값으로 선다.
        /// </para>
        /// </summary>
        private static void Sanitize(UiPreferencesData data)
        {
            if (!LocalLookSensitivity.IsValid(data.mouseSensitivity))
                data.mouseSensitivity = LocalLookSensitivity.Default;
            if (data.volumes == null) { data.volumes = Array.Empty<UiPreferencesVolume>(); return; }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            data.volumes = data.volumes
                .Where(v => v != null && !string.IsNullOrEmpty(v.channel)
                            && Enum.IsDefined(typeof(VolumeChannel), v.channel)
                            && !float.IsNaN(v.value) && !float.IsInfinity(v.value)
                            && v.value >= 0f && v.value <= 1f
                            && seen.Add(v.channel))
                .ToArray();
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
