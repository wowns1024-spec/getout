using System;
using System.Collections.Generic;

namespace GetOut.Core
{
    public static class InputFocus
    {
        // 씬 핸들 → (요청자 → 등급). 겹치면 Modal이 이기므로 요청자별 등급을 기억한다
        private static readonly Dictionary<int, Dictionary<object, InputFocusKind>> requesters = new();
        public static void ResetForTests()
        {
            requesters.Clear();
            Changed = null;
        }
        public static bool IsUiFocused(int sceneHandle)
             => requesters.TryGetValue(sceneHandle, out var set) && set.Count > 0;

        public static event Action<int, bool> Changed;   // (sceneHandle, focused)

        /// 기존 시그니처 — Modal로 동작한다. 호출부를 바꾸지 않기 위해 남긴다
        public static void Acquire(int sceneHandle, object requester)
            => Acquire(sceneHandle, requester, InputFocusKind.Modal);
        public static void Acquire(int sceneHandle, object requester, InputFocusKind kind)   // 전이("없음 → 있음")에서만 알린다 — 두 번째 요청자가 와도 상태는 안 바뀌므로 조용히 추가만
        {
            bool wasFocused = IsUiFocused(sceneHandle);
            if (!requesters.TryGetValue(sceneHandle, out var set)) 
            {
                set = new Dictionary<object, InputFocusKind>();

                requesters[sceneHandle] = set; 
            }
            // 같은 요청자가 다시 잡으면 더 강한 등급이 남는다 — 실수로 잠금이 풀리는 것을 막는다.
            // 일부러 낮추려면 Release 후 다시 Acquire 한다. enum 값이 작을수록 강하다(Modal=0, Panel=1).
            // Add는 중복 시 예외를 던지므로 쓰지 않는다.
            if (set.TryGetValue(requester, out var existing) && existing < kind)
                return;

            set[requester] = kind;
            if (!wasFocused && IsUiFocused(sceneHandle))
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
        /// 현재 등급. 포커스가 없으면 false, kind는 기본값
        public static bool TryGetKind(int sceneHandle, out InputFocusKind kind)
        {
            // TODO: 요청자 중 Modal이 하나라도 있으면 Modal
            //       없고 Panel이 있으면 Panel
            //       비어 있으면 false
            kind = InputFocusKind.Modal;
            if (!requesters.TryGetValue(sceneHandle, out var set) || set.Count == 0)
                return false;
            foreach (var k in set.Values)
            {
                if (k == InputFocusKind.Modal)
                    return true;   // Modal이 하나라도 있으면 Modal — 더 볼 것 없다
            }

            kind = InputFocusKind.Panel;   // 전부 Panel이었다
            return true;
        }
    }
}