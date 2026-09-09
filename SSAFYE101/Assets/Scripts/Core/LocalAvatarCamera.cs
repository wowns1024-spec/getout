using System;
using System.Collections.Generic;

namespace GetOut.Core
{
    /// 로컬 아바타 카메라(+AudioListener) 준비 상태. Player가 SetReady로 갱신, UI가 조회·구독.
    /// sceneHandle 키 — InputFocus와 같은 이유(멀티피어 격리)
    public static class LocalAvatarCamera
    {
        private static readonly HashSet<int> readyScenes = new();

        public static event Action<int> Ready;
        public static event Action<int> Lost;

        public static bool IsReady(int sceneHandle)
            => readyScenes.Contains(sceneHandle);

        public static void SetReady(int sceneHandle, bool ready)
        {
            bool changed = ready ? readyScenes.Add(sceneHandle) : readyScenes.Remove(sceneHandle);
            if (!changed) return;                       // 같은 상태 반복 — 조용
            if (ready) Ready?.Invoke(sceneHandle);
            else Lost?.Invoke(sceneHandle);
        }

        public static void ResetForTests()
        {
            // TODO: Clear + 이벤트 null
            readyScenes.Clear();
            Ready = null;
            Lost = null;
        }
    }
}