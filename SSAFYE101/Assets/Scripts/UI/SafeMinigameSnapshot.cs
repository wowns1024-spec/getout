using System.Collections.Generic;
using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 금고 미니게임 화면 한 장. <b>공급 피드 값 + UI 로컬 입력 상태</b>를 한 번에 담는다.
    ///
    /// <para>
    /// 피드(<see cref="SafeMinigameFeed"/>)는 매 프레임 새로 발행되고 UI 는 폴링한다.
    /// 여기 담긴 피드 값은 <b>그 프레임의 것</b>이며 보관하지 않는다 — 특히 존 반폭은
    /// 시도마다 달라져서, 진입할 때 한 번 읽어 두면 그린 폭과 판정 폭이 어긋난다.
    /// </para>
    ///
    /// <para>
    /// 반대로 <see cref="Entry"/>·<see cref="UsedDigits"/> 는 <b>내 피어에만 있는 값</b>이다.
    /// 제출 전까지 아무도 모르며, 교대해 들어온 다른 조작자에게 이어지지 않는다
    /// (팀에 남는 것은 <see cref="Records"/>·<see cref="MissCount"/> 쪽이다).
    /// </para>
    /// </summary>
    public sealed class SafeMinigameSnapshot
    {
        /// 내가 이 금고의 조작 권한자인가. 거짓이면 화면을 감춘다.
        /// 조작 이탈·강제 종료·개방 완료가 전부 이 값으로만 드러난다.
        public bool IsShown;

        /// 현재 단계. <c>Opened</c> 직후 <see cref="IsShown"/> 이 거짓이 된다.
        public SafeStage Stage;

        /// 조작자 배우 id (참고용, 0 = 없음).
        public int OperatorActorId;

        // --- 1단계: 다이얼 ---

        /// 추측 기록. <b>오래된 것부터</b>이고 32줄을 넘기면 앞이 버려진다.
        /// null 일 수 있으므로 읽는 쪽이 먼저 확인한다.
        public IReadOnlyList<SafeDialGuessRecord> Records;

        /// 총 추측 수. <see cref="Records"/> 가 잘려도 누적된다 — 「34회 중 최근 32회」를 적기 위한 값이다.
        public int TotalGuessCount;
        /// 직전에 확정된 추측(마지막 기록)과 그 순번(총 추측 수). 뷰가 자리별 색을 1초 보여주는 데 쓴다(2026-09-18 디자인 결정).
        public SafeDialGuessRecord LandedRecord;
        public int LandedSerial;
        /// 누적 미스 수.
        public int MissCount;

        /// 다음 삑까지 남은 미스 수.
        public int MissesUntilBeep;

        /// <summary>
        /// 이번 판의 입력 형식(자릿수·풀). <b>View 가 키패드와 입력 칸을 이 값으로 짓는다</b> —
        /// 상수로 지으면 공급 설정이 바뀔 때 화면만 옛 모양으로 남는다.
        /// </summary>
        public SafeDialFormat Format;

        /// 지금 키패드에 찍힌 숫자들. 최대 <see cref="Format"/> 의 자릿수만큼.
        public string Entry;

        /// 이미 쓴 숫자의 비트 집합. 중복 금지를 UI 가 먼저 반영해 버튼을 잠근다.
        public int UsedDigits;

        /// 제출 버튼이 살아 있는가. 4칸이 차고 형식이 맞고 직전 제출 쿨다운이 끝났을 때만 참.
        public bool CanSubmit;

        // --- 2단계: 자물쇠 ---

        /// 마커 위치 0~1. <b>이 피어의 현재 틱 기준으로 이미 계산된 값</b>이라 UI 가 시간을 재지 않는다.
        public float BarPosition01;

        /// 존 중심 0~1.
        public float ZoneCenter01;

        /// 존 반폭. 존 = [중심 − 반폭, 중심 + 반폭].
        public float ZoneHalfWidth01;

        /// 현재 연속 성공 수(0~3). 4가 되면 해금되어 3단계로 넘어간다.
        public int LockStreak;

        // --- 3단계: 개방 ---

        /// 연타 게이지 0~1.
        public float OpenProgress01;

        // --- 공통 ---

        /// 이 금고에서 지금까지 난 삑 수. 집주인에게 간 정보량이다.
        public int BeepCount;

        /// 방금 삑이 났는가(이번 프레임에 <see cref="BeepCount"/> 가 올랐다).
        /// <b>강조 표시에만 쓴다</b> — 소리·화면 플래시는 넣지 않는다.
        public bool BeepJustRaised;

        // --- 거부 통지 ---

        /// E 로 조작을 시작하려다 거부된 사유. <c>None</c> 이면 표시할 것이 없다.
        /// 이것은 <see cref="IsShown"/> 이 거짓일 때 온다 — 화면이 닫힌 채로도 떠야 한다.
        public SafeOperationDenyReason DenyReason;

        /// 거부 문구(현재 언어).
        public string DenyText;

        /// 거부 표시를 가르는 값. 같은 사유가 연달아 와도 이 값이 올라 다시 띄운다.
        public int DenyRevision;

        /// <summary>표시할 것이 하나라도 있는가. 패널이 닫혀 있어도 거부 문구는 뜬다.</summary>
        public bool HasAnything => IsShown || DenyReason != SafeOperationDenyReason.None;
    }
}
