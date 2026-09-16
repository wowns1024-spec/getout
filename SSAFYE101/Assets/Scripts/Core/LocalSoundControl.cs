
using System.Collections.Generic;


namespace GetOut.Core
{
    /// 피어(씬)별 IVolumeControl 등록소. SoundManager가 Publish, UI가 TryGet (-390).
    /// static 금지 원칙(-91)은 SoundManager에 적용되는 것 — Core의 씬 핸들 키 계약은 -249·-363과 같은 예외.
    public static class LocalSoundControl
    {
        private static readonly Dictionary<int, IVolumeControl> controls = new();

        public static bool TryGet(int sceneHandle, out IVolumeControl control)
        {
            if (controls.TryGetValue(sceneHandle, out IVolumeControl c))
            {
                control = c;
                return true;
            }
            control = null;
            return false;
        }
        public static void Publish(int sceneHandle, IVolumeControl control)
        {
            controls[sceneHandle] = control;
        }
        public static void Clear(int sceneHandle, IVolumeControl control)
        {
            if (!controls.TryGetValue(sceneHandle, out IVolumeControl c)) return;
            if (!ReferenceEquals(c, control)) return;   // 남의 등록을 지우지 않는다 — 씬 재로드로 새 SoundManager가 게시한 뒤 옛 것의 늦은 OnDestroy가 올 수 있다
            controls.Remove(sceneHandle);
        }
        public static void ResetForTests()
        {
            controls.Clear();
        }
    }
}