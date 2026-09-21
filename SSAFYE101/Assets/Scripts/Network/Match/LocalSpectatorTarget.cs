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
    ///
    /// <para>
    /// <b>게시자를 값과 같이 들고 소유권을 가린다</b>(J2 리뷰 2026-09-21).
    /// <c>LocalPlayerHealth</c> · <c>LocalPlayerStamina</c> · <c>LocalSoundControl</c> 과 같은 가드다.
    /// 씬 핸들만으로는 <b>같은 씬 안에서</b> 게시자가 사라졌다 다시 서는 경우를 못 막는다 —
    /// 씬 재로드는 핸들이 바뀌어 안전하지만, 한 씬 안에서 옛 게시자의 늦은 <see cref="Clear"/> 가
    /// 새 게시자의 값을 지울 수 있었다.
    /// </para>
    /// </summary>
    public static class LocalSpectatorTarget
    {
        private static readonly Dictionary<int, (object publisher, PlayerId id)> targets = new();

        /// <summary>대상이 바뀌었다. (sceneHandle, 대상) — 대상이 없으면 <see cref="PlayerId.None"/>.</summary>
        public static event Action<int, PlayerId> Changed;

        /// <summary>지금 대상. 없으면 <see cref="PlayerId.None"/> 이다.</summary>
        public static PlayerId Get(int sceneHandle)
            => targets.TryGetValue(sceneHandle, out var v) ? v.id : PlayerId.None;

        /// <summary>
        /// 대상을 게시한다. <b>같은 값이면 알리지 않는다</b> — 구독자가 매 프레임 카메라를 다시
        /// 붙이는 것을 막는다(<see cref="LocalAvatarCamera"/> 의 갱신 규칙과 같다).
        ///
        /// <para>
        /// <b>게시는 언제나 소유권을 가져간다.</b> <paramref name="publisher"/> 는 게시자 자신을
        /// 넘긴다(보통 <c>this</c>). 게시는 살아 있는 쪽이 지금 하는 행동이므로 막지 않는다 —
        /// 막아야 하는 것은 이미 죽은 게시자의 늦은 <see cref="Clear"/> 뿐이다.
        /// </para>
        ///
        /// <para>
        /// <b>쓰기가 알림 스킵보다 먼저다.</b> 값이 같아도 소유권은 넘어가야 한다. 안 그러면
        /// 같은 대상을 보던 새 게시자가 소유권을 못 받고, 옛 게시자의 늦은 <see cref="Clear"/> 가
        /// <see cref="ReferenceEquals"/> 를 통과해 새 게시를 지운다 — 고치려던 바로 그 구멍이다.
        /// </para>
        ///
        /// <para>
        /// <b><see cref="PlayerId.None"/> 을 게시하면 그 씬의 대상을 지운다</b>(= 관전 종료).
        /// 결과는 <see cref="Clear"/> 와 같아 보이지만 <b>소유권 가드가 없다</b> — 아래 참고.
        /// </para>
        ///
        /// <para>
        /// <b>구독자 예외를 가둔다.</b> 게시자는 UI 인데, Player 구독자가 새 대상에 관전 카메라를
        /// 붙이다 던지면 그 예외가 UI 의 게시 경로로 번져선 안 된다.
        /// </para>
        /// </summary>
        public static void Set(int sceneHandle, object publisher, PlayerId id)
        {
            // 없으면 default = (null, PlayerId(0) = None) 이라, Get 을 또 부르지 않고 이 한 번으로 가른다.
            targets.TryGetValue(sceneHandle, out var current);

            // 쓰기가 먼저 — 같은 값이어도 소유권은 새 게시자에게 넘어가야 한다(위 문단).
            if (id.IsValid) { targets[sceneHandle] = (publisher, id); }
            else { targets.Remove(sceneHandle); }

            if (current.id.Equals(id)) { return; }

            try { Changed?.Invoke(sceneHandle, id); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>
        /// 그 씬의 게시를 지운다. <b>씬이 내려갈 때</b> 게시자가 자기 정리 경로에서 부른다.
        ///
        /// <para>
        /// <b><see cref="Set"/> 에 <see cref="PlayerId.None"/> 을 넣는 것과 다르다.</b>
        /// 값의 결과는 둘 다 <see cref="PlayerId.None"/> 이고 알림도 한 번씩 나가지만,
        /// 뜻과 소유권 취급이 갈린다.
        /// <list type="bullet">
        /// <item><see cref="Clear"/> = <b>내가 내려간다</b>. 그 사이 새 게시자가 들어섰으면
        /// 내 정리가 남의 값을 지우면 안 되므로 <b>현재 소유자일 때만</b> 지운다.</item>
        /// <item><see cref="Set"/>(…, <see cref="PlayerId.None"/>) = <b>관전을 끝낸다</b>.
        /// 살아 있는 쪽의 현재 의사 표시라 가드 없이 지운다.</item>
        /// </list>
        /// </para>
        /// </summary>
        public static void Clear(int sceneHandle, object publisher)
        {
            if (!targets.TryGetValue(sceneHandle, out var v)) { return; }
            if (!ReferenceEquals(v.publisher, publisher)) { return; }   // 남의 게시를 지우지 않는다

            targets.Remove(sceneHandle);   // 제거가 먼저 — 정리는 실제로 성공한 것

            try { Changed?.Invoke(sceneHandle, PlayerId.None); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>테스트 사이에 정적 상태를 비운다.</summary>
        public static void ResetForTests()
        {
            targets.Clear();
            Changed = null;
        }
    }
}
