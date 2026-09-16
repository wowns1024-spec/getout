using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>씬별 표시 영역만 공유한다. 입력·공급 결과·표시 시간을 변경하지 않는다.</summary>
    public static class HudFeedbackLayout
    {
        private static readonly Dictionary<int, HashSet<object>> CentralOwners = new();
        private static readonly Dictionary<int, Dictionary<object, float>> TopNotices = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            CentralOwners.Clear(); TopNotices.Clear();
            SceneManager.sceneUnloaded -= Unloaded;
            SceneManager.sceneUnloaded += Unloaded;
        }

        public static bool HasCentralFeedback(int scene) => CentralOwners.ContainsKey(scene);

        public static void SetCentralFeedback(int scene, object owner, bool visible)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (visible)
            {
                if (!CentralOwners.TryGetValue(scene, out var owners)) CentralOwners.Add(scene, owners = new());
                owners.Add(owner);
            }
            else if (CentralOwners.TryGetValue(scene, out var owners))
            {
                owners.Remove(owner);
                if (owners.Count == 0) CentralOwners.Remove(scene);
            }
        }

        public static void SetTopNotice(int scene, object owner, float? bottom)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (bottom.HasValue && !float.IsNaN(bottom.Value) && !float.IsInfinity(bottom.Value))
            {
                if (!TopNotices.TryGetValue(scene, out var notices)) TopNotices.Add(scene, notices = new());
                notices[owner] = bottom.Value;
            }
            else if (TopNotices.TryGetValue(scene, out var notices))
            {
                notices.Remove(owner);
                if (notices.Count == 0) TopNotices.Remove(scene);
            }
        }

        public static float TrapNoticeTop(int scene)
        {
            float top = -150;
            if (TopNotices.TryGetValue(scene, out var notices))
                foreach (float bottom in notices.Values) top = Mathf.Min(top, bottom - 12);
            return top;
        }

        public static void Release(int scene, object owner)
        {
            SetCentralFeedback(scene, owner, false);
            SetTopNotice(scene, owner, null);
        }

        private static void Unloaded(Scene scene)
        {
            CentralOwners.Remove(scene.handle); TopNotices.Remove(scene.handle);
        }
    }
}
