using System;

namespace GetOut.UI
{
    /// <summary>금고 미니게임 화면이 읽는 자리. View 는 이 인터페이스만 알고 피드를 직접 보지 않는다.</summary>
    public interface ISafeMinigameSource
    {
        SafeMinigameSnapshot CurrentSnapshot { get; }
        event Action Changed;

        /// <summary>
        /// 현재 언어의 문구를 낸다. 문구가 없으면 빈 문자열이다 — <b>키를 화면에 내보이지 않는다.</b>
        /// View 가 표를 직접 들지 않게 여기로 모은다.
        /// </summary>
        string Format(string key, params object[] args);

        // --- 1단계 키패드 입력. 전부 「요청」이며 성공을 뜻하지 않는다 ---

        /// <summary>숫자 한 칸을 넣는다. 풀 밖·중복·자리 초과는 조용히 무시한다.</summary>
        void AppendDigit(int digit);

        /// <summary>마지막 한 칸을 지운다.</summary>
        void Backspace();

        /// <summary>입력 칸을 전부 비운다.</summary>
        void ClearEntry();

        /// <summary>
        /// 현재 입력을 제출한다. 형식이 맞을 때만 실제로 나가며, 나간 뒤에는 입력 칸을 비운다.
        /// 반환값은 <b>보냈는가</b>이지 <b>맞았는가</b>가 아니다 — 정답 여부는 기록으로만 온다.
        /// </summary>
        bool Submit();

        /// <summary>조작에서 빠져나간다(Esc·닫기 버튼). 우클릭과 같은 곳으로 들어간다.</summary>
        void RequestRelease();
    }
}
