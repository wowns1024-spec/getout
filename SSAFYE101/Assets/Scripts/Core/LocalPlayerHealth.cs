using System;
using UnityEngine;
using System.Collections.Generic;

namespace GetOut.Core
{
    /// 로컬 플레이어 체력. Player가 Publish로 갱신, UI가 조회·구독.
    /// sceneHandle 키 — InputFocus·LocalAvatarCamera와 같은 이유(멀티피어 격리)
    ///
    /// 규약: Publish는 값이 실제로 바뀐 시점에만 부른다.
    ///       중복 제거는 게시자 쪽(Fusion ChangeDetector)이 담당하고,
    ///       여기서 float 비교로 다시 거르지 않는다.
    public static class LocalPlayerHealth
    {

        private static readonly Dictionary<int, (object publisher, float current, float max)> values = new();
        /// (sceneHandle, current, max)
        public static event Action<int, float, float> Changed;

        /// 아바타가 사라짐 — UI가 바를 숨길 수 있도록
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
            catch(Exception e)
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
                // Despawned에서 불린다. 구독자 예외가 여기로 새면 Fusion 디스폰 콜백이 끊겨
                // 같은 오브젝트의 다른 NetworkBehaviour 정리까지 멈춘다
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
