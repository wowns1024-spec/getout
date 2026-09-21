using System;
using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Core
{
    /// 머리 위 네임태그 앵커 레지스트리. 아바타(Player)가 Register/Unregister 하고 UI가 열거한다.
    ///
    /// <see cref="LocalPlayerHealth"/> 와 같은 Player→UI 브리지지만 <b>한 씬에 하나가 아니라
    /// 한 씬에 여럿</b>이다 — 화면의 모든 아바타가 각자 자기 머리 앵커를 등록한다.
    /// UI 는 이 레지스트리만 본다: Player 어셈블리를 참조하지 않고, Fusion 타입도 만지지 않는다.
    ///
    /// sceneHandle 키 — 멀티피어 격리(<see cref="LocalPlayerHealth"/> 와 같은 이유. 한 프로세스에
    /// 두 피어가 뜨는 테스트에서 남의 씬 아바타가 섞이지 않게).
    ///
    /// <b>소유자를 int 로 싣는 이유.</b> <c>GetOut.Core</c> 는 <c>GetOut.Network</c> 를 참조하지
    /// 않아 <c>PlayerId</c> 를 담지 못한다(참조가 반대 방향이다). 그래서 <c>PlayerRef.RawEncoded</c>
    /// 원값을 그대로 싣고, UI 가 <c>new PlayerId(ownerEncoded)</c> 로 감싼다. 그 원값이 곧
    /// <c>PlayerId.Value</c> 다(<c>FusionLobbyBackend.ToPlayerId</c>).
    ///
    /// <b>위치는 여기 담지 않는다.</b> 아바타는 매 프레임 움직이므로 UI 가 <see cref="Anchor.Head"/>
    /// 의 <c>position</c> 을 직접 읽는다. <see cref="Changed"/> 는 <b>집합이 바뀔 때만</b>
    /// (등록·해제) 울린다 — 위치가 바뀔 때마다 울리면 매 프레임 이벤트가 된다.
    public static class PlayerNameplates
    {
        /// 한 아바타의 네임태그 앵커. UI 가 읽는 값이다.
        public readonly struct Anchor
        {
            /// 이 아바타가 있는 씬. UI 는 자기 씬 것만 그린다.
            public readonly int SceneHandle;

            /// 소유자. <c>PlayerRef.RawEncoded</c> == <c>PlayerId.Value</c>. UI 가 이 값으로
            /// 명부에서 이름·역할을 찾는다.
            public readonly int OwnerEncoded;

            /// 네임태그가 붙을 머리 위 지점. UI 가 <c>position</c> 을 매 프레임 읽는다.
            public readonly Transform Head;

            /// 이 아바타가 이 피어 자신인가. UI 가 본인 이름을 빼는 데 쓴다(본인 머리 위는 비운다).
            public readonly bool IsLocal;

            public Anchor(int sceneHandle, int ownerEncoded, Transform head, bool isLocal)
            {
                SceneHandle = sceneHandle;
                OwnerEncoded = ownerEncoded;
                Head = head;
                IsLocal = isLocal;
            }
        }

        // 게시자(앵커 컴포넌트 인스턴스) → 항목. 게시자를 키로 두어 재등록이 덮고,
        // 해제가 자기 것만 지운다 — LocalPlayerHealth 가 publisher 로 소유권을 가르는 것과 같다.
        private static readonly Dictionary<object, Anchor> anchors = new();

        /// 앵커 집합이 바뀌었다(등록·해제). 위치 변화로는 울리지 않는다 — 위 설명.
        public static event Action Changed;

        public static void Register(object publisher, int sceneHandle, int ownerEncoded, Transform head, bool isLocal)
        {
            if (publisher == null) { return; }

            anchors[publisher] = new Anchor(sceneHandle, ownerEncoded, head, isLocal);

            Notify();
        }

        public static void Unregister(object publisher)
        {
            if (publisher == null) { return; }

            // 실제로 지운 것이 있을 때만 알린다. 없는 것을 지웠다고 UI 를 깨우지 않는다.
            if (anchors.Remove(publisher)) { Notify(); }
        }

        /// 이 씬의 앵커를 <paramref name="into"/> 에 채운다. <b>할당 없이</b> 쓰라고 List 를 받는다 —
        /// UI 가 매 프레임 부를 수 있다. 먼저 비우고 채운다.
        public static void CopyForScene(int sceneHandle, List<Anchor> into)
        {
            if (into == null) { return; }

            into.Clear();

            foreach (var pair in anchors)
            {
                if (pair.Value.SceneHandle == sceneHandle) { into.Add(pair.Value); }
            }
        }

        private static void Notify()
        {
            try { Changed?.Invoke(); }
            catch (Exception e)
            {
                // 구독자 예외가 게시자(Fusion Spawned/Despawned 콜백)로 새면 같은 오브젝트의
                // 다른 NetworkBehaviour 정리까지 멈춘다 — LocalPlayerHealth 와 같은 이유로 여기서 삼킨다.
                Debug.LogException(e);
            }
        }

        public static void ResetForTests()
        {
            anchors.Clear();
            Changed = null;
        }
    }
}
