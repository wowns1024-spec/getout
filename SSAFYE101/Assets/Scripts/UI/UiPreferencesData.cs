using System;
using System.Linq;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 채널 하나의 저장된 음량. <b>채널을 이름으로 적는다</b>(2026-09-17 Player/Sound 지정).
    ///
    /// <para>
    /// 열거형 순서로 적으면 채널이 늘거나 순서가 바뀔 때 <b>옛 파일의 값이 다른 채널에 붙는다</b> —
    /// 조용히 틀리고 사용자는 「왜 음악만 작지」로 겪는다. 이름으로 적으면 모르는 이름은 무시하면 되고,
    /// 채널이 늘어도 <b>저장 형식 자체는 바뀌지 않는다.</b>
    /// </para>
    /// </summary>
    [Serializable]
    public sealed class UiPreferencesVolume
    {
        public string channel;
        public float value;
    }

    [Serializable]
    public sealed class UiPreferencesData
    {
        public int version = 1;
        public string quality;
        public string language;
        public int width, height;
        public FullScreenMode mode;
        // 추가 필드이므로 v1 호환을 유지한다. 누락·손상 값은 Store에서 기본값으로 복구한다.
        public float mouseSensitivity = GetOut.Core.LocalLookSensitivity.Default;
        public UiPreferencesBinding[] bindings = Array.Empty<UiPreferencesBinding>();

        /// <summary>
        /// 채널별 음량. <b>버전을 올리지 않는다</b> — 더한 필드이지 바꾼 필드가 아니다.
        ///
        /// <para>
        /// 버전을 2 로 올리면 옛 빌드가 이 파일을 <c>FutureVersion</c> 으로 보고 <b>저장을 통째로 거부한다.</b>
        /// 음량 한 줄 때문에 해상도·언어까지 못 쓰게 만들 이유가 없다. 옛 빌드는 이 필드를 무시하고,
        /// 옛 파일에는 이 필드가 없어 빈 배열로 읽힌다 — 양쪽이 서로를 깨지 않는다.
        /// </para>
        /// </summary>
        public UiPreferencesVolume[] volumes = Array.Empty<UiPreferencesVolume>();

        /// <summary>
        /// <b>배열까지 복사한다.</b> <c>MemberwiseClone</c> 은 참조만 베끼므로, 그대로 두면 사본을 고칠 때
        /// 원본까지 바뀐다 — 확정값과 미리보기가 같은 배열을 보게 되는 자리다.
        /// </summary>
        public UiPreferencesData Copy()
        {
            var copy = (UiPreferencesData)MemberwiseClone();
            copy.bindings = bindings == null ? Array.Empty<UiPreferencesBinding>()
                : bindings.Select(v => v == null ? null : new UiPreferencesBinding { id = v.id, path = v.path }).ToArray();
            copy.volumes = volumes == null
                ? Array.Empty<UiPreferencesVolume>()
                : volumes.Select(v => new UiPreferencesVolume { channel = v.channel, value = v.value }).ToArray();
            return copy;
        }
        public bool SameDisplay(UiPreferencesData other) => other != null && width == other.width && height == other.height && mode == other.mode;
    }
}
