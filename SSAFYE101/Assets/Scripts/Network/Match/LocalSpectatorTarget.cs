using System;
using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 「지금 누구를 관전하고 있나」 (-495). <b>UI 가 게시하고 Player(관전 카메라)가 구독한다.</b>
    /// <c>GetOut.Core</c> 의 <see cref="LocalAvatarCamera"/> 와 방향만 반대인 같은 모양이다.
    ///
    /// <para>
    /// <b>왜 <c>GetOut.Core</c> 가 아니라 여기인가.</b> Core 는 아무것도 참조하지 않아
    /// <see cref="PlayerId"/> 를 쓸 수 없고, 두면 <c>int</c> 로 낮춘 뒤 양쪽이 각자 되돌려야 한다.
    /// <c>GetOut.UI</c> 와 <c>GetOut.Player</c> 는 <b>둘 다 <c>GetOut.Network</c> 를 참조하므로</b>
    /// 여기 두면 타입이 그대로 간다. 관전 대상 판정(<see cref="SpectatorTargetRules"/>)도 이미 이
    /// 어셈블리에 있다.
    /// </para>
    ///
    /// <para>
    /// <b>씬 핸들로 가른다.</b> 한 프로세스에 여러 피어를 띄우는 실측에서 값이 섞이지 않게 하려는
    /// 것이고, <see cref="LocalAvatarCamera"/> · <c>InputFocus</c> 와 같은 이유다.
    /// </para>
    ///
    /// <para>
    /// <b>이것은 로컬 표현이다.</b> 복제하지 않으며 경기 판정에 쓰지 않는다. 피어 간 일치는 보장하지
    /// 않는다 — 누구를 보고 있는지는 그 피어의 화면 문제다(<see cref="SpectatorTargetRules"/> 와
    /// 같은 문구, UI 결정 2026-09-04).
    /// </para>
    ///
    /// <para>
    /// <b>게시하는 쪽(UI)이 유효성을 거른다.</b> 이 게시판은 값만 든다 — 무엇을 <see cref="Set"/>
    /// 할지는 <see cref="NetworkServices.CanSpectate"/> 로 걸러 UI 가 정한다. 여기서 판정하지 않는다.
    /// </para>
    /// </summary>
    public static class LocalSpectatorTarget
    {
        private static readonly Dictionary<int, PlayerId> targets = new();

        /// <summary>대상이 바뀌었다. (sceneHandle, 대상) — 대상이 없으면 <see cref="PlayerId.None"/>.</summary>
        public static event Action<int, PlayerId> Changed;

        /// <summary>지금 대상. 없으면 <see cref="PlayerId.None"/> 이다.</summary>
        public static PlayerId Get(int sceneHandle)
            => targets.TryGetValue(sceneHandle, out var id) ? id : PlayerId.None;

        /// <summary>
        /// 대상을 게시한다. <b>같은 값이면 알리지 않는다</b> — 구독자가 매 프레임 카메라를 다시
        /// 붙이는 것을 막는다(<see cref="LocalAvatarCamera"/> 의 갱신 규칙과 같다).
        /// 무효값(<see cref="PlayerId.None"/>)을 게시하면 그 씬의 대상을 지운다.
        ///
        /// <para>
        /// <b>구독자 예외를 가둔다.</b> 게시자는 UI 인데, Player 구독자가 새 대상에 관전 카메라를
        /// 붙이다 던지면 그 예외가 UI 의 게시 경로로 번져선 안 된다(가족 중 <c>LocalBgm</c> 과 같은
        /// 처리). 없으면 key 없는 default 는 <see cref="PlayerId.None"/> 과 같아 조회 한 번으로 가른다.
        /// </para>
        /// </summary>
        public static void Set(int sceneHandle, PlayerId id)
        {
            // 없으면 default(PlayerId) = None(Value 0) 이라, Get 을 또 부르지 않고 이 한 번으로 가른다.
            targets.TryGetValue(sceneHandle, out var current);

            if (current.Equals(id)) { return; }

            if (id.IsValid) { targets[sceneHandle] = id; }
            else { targets.Remove(sceneHandle); }

            try { Changed?.Invoke(sceneHandle, id); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>그 씬의 게시를 지운다. 씬이 내려갈 때 부른다.</summary>
        public static void Clear(int sceneHandle) => Set(sceneHandle, PlayerId.None);

        /// <summary>테스트 사이에 정적 상태를 비운다.</summary>
        public static void ResetForTests()
        {
            targets.Clear();
            Changed = null;
        }
    }
}
