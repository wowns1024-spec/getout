using System;
using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Core
{
    /// 로컬 아바타가 고른 BGM 상태 (-481). Player 가 Publish 로 갱신, 씬의 BgmPlayer 가 구독.
    /// sceneHandle 키 — LocalPlayerHealth·InputFocus 와 같은 이유(멀티피어 격리).
    ///
    /// <b>방향이 LocalSfx 와 반대다.</b> LocalSfx 는 씬의 SoundManager 가 게시하고 아바타가 조회하는데,
    /// 이쪽은 아바타가 게시하고 씬의 BgmPlayer 가 구독한다 — 판정에 필요한 것(국면·금고·전투)이
    /// 전부 아바타 쪽에 있고, 곡 배선은 씬 쪽에 있기 때문이다.
    ///
    /// 규약: Publish 는 값이 실제로 바뀐 시점에만 부른다(게시자 쪽에서 이전 값과 비교해 거른다).
    ///       게시자가 없으면 TryGet 이 거짓이고 BgmPlayer 는 자기 defaultState 를 쓴다.
    public static class LocalBgm
    {
        private static readonly Dictionary<int, (object publisher, BgmState state)> values = new();

        /// (sceneHandle, state)
        public static event Action<int, BgmState> Changed;

        /// 아바타가 사라짐 — BgmPlayer 가 곡을 멈출 수 있도록
        public static event Action<int> Cleared;

        /// 구독이 늦은 BgmPlayer 용. 게시는 값이 바뀔 때만 오므로, 경기 도중 켜진 BgmPlayer 가
        /// 다음 Changed 를 기다리면 몇 분 동안 로비 곡에 눌러앉는다.
        public static bool TryGet(int sceneHandle, out BgmState state)
        {
            if (values.TryGetValue(sceneHandle, out var v))
            {
                state = v.state;
                return true;
            }
            state = default;
            return false;
        }

        public static void Publish(int sceneHandle, object publisher, BgmState state)
        {
            values[sceneHandle] = (publisher, state);   // 새 게시자가 소유권을 가져간다
            try { Changed?.Invoke(sceneHandle, state); }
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
                // Despawned 에서 불린다. 구독자 예외가 여기로 새면 Fusion 디스폰 콜백이 끊겨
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
