using System;
using System.Collections.Generic;

namespace GetOut.Core
{
    public static class InputFocus
    {
        private static readonly Dictionary<int, HashSet<object>> requesters = new();
        public static void ResetForTests()
        {
            requesters.Clear();
            Changed = null;
        }
        public static bool IsUiFocused(int sceneHandle)
             => requesters.TryGetValue(sceneHandle, out var set) && set.Count > 0;

        public static event Action<int, bool> Changed;   // (sceneHandle, focused)

        public static void Acquire(int sceneHandle, object requester)   // 전이("없음 → 있음")에서만 알린다 — 두 번째 요청자가 와도 상태는 안 바뀌므로 조용히 추가만
        {
            bool wasFocused = IsUiFocused(sceneHandle);
            if (!requesters.TryGetValue(sceneHandle, out var set)) 
            { 
                set = new HashSet<object>(); 
                requesters[sceneHandle] = set; 
            }
            set.Add(requester);
            if(!wasFocused && IsUiFocused(sceneHandle))
            {
                Changed?.Invoke(sceneHandle, true);
            }
        }
        public static void Release(int sceneHandle, object requester)
        { 
            bool wasFocused = IsUiFocused(sceneHandle);
           
            if (requesters.TryGetValue(sceneHandle, out var set))
            {
                set.Remove(requester);
                if (set.Count <= 0) requesters.Remove(sceneHandle);
                if (wasFocused && !IsUiFocused(sceneHandle)) Changed?.Invoke(sceneHandle, false);
            }
            
        }
    }
}