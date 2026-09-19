using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>씬별 휠 표시 소유권만 공유한다. 입력 잠금·선택·게임 상태를 변경하지 않는다.</summary>
    public static class TrapWheelPresentation
    {
        private static readonly Dictionary<int, HashSet<object>> Owners = new();
        public const float NonessentialAlpha = .45f;
        public static event Action<int> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Owners.Clear(); Changed = null;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        public static bool IsOpen(int sceneHandle) => Owners.TryGetValue(sceneHandle, out var owners) && owners.Count > 0;

        public static void SetOpen(int sceneHandle, object owner, bool open)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            bool before = IsOpen(sceneHandle);
            if (open)
            {
                if (!Owners.TryGetValue(sceneHandle, out var owners)) Owners.Add(sceneHandle, owners = new HashSet<object>());
                owners.Add(owner);
            }
            else if (Owners.TryGetValue(sceneHandle, out var owners))
            {
                owners.Remove(owner);
                if (owners.Count == 0) Owners.Remove(sceneHandle);
            }
            if (before != IsOpen(sceneHandle)) Changed?.Invoke(sceneHandle);
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (Owners.Remove(scene.handle)) Changed?.Invoke(scene.handle);
        }
    }
}
