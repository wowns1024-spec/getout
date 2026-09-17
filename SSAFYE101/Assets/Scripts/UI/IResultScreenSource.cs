using System;

namespace GetOut.UI
{
    /// <summary>
    /// 결과 화면이 읽고 요청하는 자리. View 는 이 면만 알고 Network 를 직접 보지 않는다.
    ///
    /// <para>
    /// 요청 셋은 전부 <b>「보냈다」이지 「됐다」가 아니다.</b> 복귀가 실제로 끝났는지는
    /// 새 로비가 준비되고 구독이 연결된 뒤에야 알 수 있고, 씬 로드 완료만으로 추론하지 않는다(승인본 §5).
    /// </para>
    /// </summary>
    public interface IResultScreenSource
    {
        ResultScreenSnapshot CurrentSnapshot { get; }
        event Action Changed;

        /// <summary>현재 언어 문구. 없으면 빈 문자열이며 키를 화면에 내보이지 않는다.</summary>
        string Format(string key, params object[] args);

        /// <summary>파티 전원을 로비로 되돌린다. <b>Host 만 부른다.</b> 중복 요청은 공급자가 막는다.</summary>
        void RequestPartyReturn();

        /// <summary>나가기 확인창을 연다. 여는 것과 실행하는 것을 나눈다 — 진입 입력을 확정으로 재사용하지 않는다.</summary>
        void OpenLeaveConfirm();

        /// <summary>확인창을 닫는다(취소·Esc). <b>안전 행동이므로 아무것도 실행하지 않는다.</b></summary>
        void CancelLeaveConfirm();

        /// <summary>경기에서 나간다. 파티를 떠나 메인 메뉴로 간다 — 전원 복귀와 다른 행동이다.</summary>
        void ConfirmLeave();
    }
}
