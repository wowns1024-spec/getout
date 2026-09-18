using System;
using UnityEngine;
using System.Collections.Generic;

namespace GetOut.Core
{
    /// 로컬 플레이어 스태미너. Player가 Publish로 갱신, UI가 조회·구독 — LocalPlayerHealth 와 같은 계약.
    /// sceneHandle 키 — InputFocus·LocalAvatarCamera와 같은 이유(멀티피어 격리)
    ///
    /// 규약: Publish는 값이 실제로 바뀐 시점에만 부른다(게시자 쪽 ChangeDetector가 거른다).
    ///       UI는 막대만 그린다 — 숫자를 쓰지 않으므로 소수 정밀도는 중요하지 않다(2026-09-18 디자인 결정).
    ///       게시자가 없으면 TryGet 이 거짓이고 UI는 막대를 숨긴다 — 0 으로 그리지 않는다.
    public static class LocalPlayerStamina
    {
        private static readonly Dictionary<int, (object publisher, float current, float max)> values = new();

        /// (sceneHandle, current, max)
        public static event Action<int, float, float> Changed;

        /// 아바타가 사라짐 — UI가 막대를 숨길 수 있도록
        public static event Action<int> Cleared;

        public static bool TryGet(int sceneHandle, out float current, out float max)
        {
            if (values.TryGetValue(sceneHandle, out var v))
            {
                current = v.current;
                max = v.max;
                return true;
            }
            current = 0f;
            max = 0f;
            return false;
        }

        public static void Publish(int sceneHandle, object publisher, float current, float max)
        {
            values[sceneHandle] = (publisher, current, max);   // 새 게시자가 소유권을 가져간다
            try { Changed?.Invoke(sceneHandle, current, max); }
            catch (Exception e)
            {
                // 구독자 예외가 게시자(Render 루프)로 번지면 뒤따르는 변경 감지가 통째로 끊긴다
                Debug.LogException(e);
            }
        }

        public static void Clear(int sceneHandle, object publisher)
        {
            if (!values.TryGetValue(sceneHandle, out var v)) return;
            if (!ReferenceEquals(v.publisher, publisher)) return;
            values.Remove(sceneHandle);   // 제거가 먼저 — 정리는 실제로 성공한 것
            try { Cleared?.Invoke(sceneHandle); }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public static void ResetForTests()
        {
            values.Clear();
            Changed = null;
            Cleared = null;
        }
    }
}