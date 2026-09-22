using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 금고 미니게임 화면 한 장 — UI가 그리는 데 필요한 값을 한 번에 담는다.
    //
    // 순수 어셈블리에 둔다. 어댑터(NetworkSafeAuthority)의 값을 그대로 넘기지 않고 접어 내는 이유가 둘이다.
    //
    // 하나, <b>LockBarStartTick 은 Fusion 틱이다.</b> 그 값으로 바 위치를 구하려면 Runner.Tick·TickRate 가
    // 필요한데, 그것을 UI 에 넘기면 UI 계층에 Fusion 이 노출된다(계약 v1 불변조건 3 위반). 그래서 위치를
    // <b>우리가 계산해 결과만</b> 낸다(BarPosition01).
    //
    // 둘, 추측 기록은 함수 호출(TryGetDialRecord(i))이라 값 하나로 넘길 수 없다. 발행 시점의 스냅샷을
    // 목록으로 담는다 — UI 가 프레임마다 어댑터를 되묻지 않아도 된다.
    //
    // 조작 중이 아니면 IsShown 이 거짓이다. UI 는 그때 미니게임 화면을 감춘다.
    public readonly struct SafeMinigameState
    {
        public readonly bool IsShown;          // 내 배우가 이 금고의 조작 권한자일 때만 참
        public readonly SafeStage Stage;
        public readonly int OperatorActorId;

        // 1단계 숫자야구
        public readonly IReadOnlyList<SafeDialGuessRecord> DialRecords; // 오래된 것부터, 넘치면 앞이 버려진다
        public readonly int DialTotalGuessCount;
        public readonly int DialMissCount;

        // 2단계 자물쇠(스타포스형 타이밍 바) — 마커와 존을 0~1 좌표로 그린다
        public readonly float BarPosition01;   // 이 피어의 현재 틱에서 마커 위치(우리가 계산한 값)
        public readonly float ZoneCenter01;
        public readonly float ZoneHalfWidth01;
        public readonly int LockStreak;        // 연속 성공 수

        // 3단계 연타
        public readonly float OpenProgress01;

        // 미니게임 안에서 실수할 때마다 는다 — 소리(실패음)와 화면 표시가 같은 값을 본다
        public readonly int BeepCount;

        // 1단계 입력 형식 — 자릿수와 숫자 풀(닫힌 구간). 키패드가 이 값으로 버튼을 만들고 제출 전에 형식을 거른다.
        //
        // <b>UI 가 상수로 추정하지 않게 싣는다.</b> 형식 불량 제출은 Host 가 통지 없이 버리므로, 상수가 설정과
        // 어긋나면 "제출했는데 아무 반응이 없음"으로만 드러나고 로그도 없다. 그런 조용한 어긋남은 값을 한 곳
        // (금고 설정)에서 흘려 보내는 것으로 막는다. 0 은 "발행되지 않았다"(옛 생성자·Hidden)이다.
        public readonly int DialDigitCount;
        public readonly int DialPoolMin;
        public readonly int DialPoolMax;

        public SafeMinigameState(bool isShown, SafeStage stage, int operatorActorId,
            IReadOnlyList<SafeDialGuessRecord> dialRecords, int dialTotalGuessCount, int dialMissCount,
            float barPosition01, float zoneCenter01, float zoneHalfWidth01, int lockStreak,
            float openProgress01, int beepCount,
            int dialDigitCount, int dialPoolMin, int dialPoolMax)
        {
            IsShown = isShown;
            Stage = stage;
            OperatorActorId = operatorActorId;
            DialRecords = dialRecords;
            DialTotalGuessCount = dialTotalGuessCount;
            DialMissCount = dialMissCount;
            BarPosition01 = barPosition01;
            ZoneCenter01 = zoneCenter01;
            ZoneHalfWidth01 = zoneHalfWidth01;
            LockStreak = lockStreak;
            OpenProgress01 = openProgress01;
            BeepCount = beepCount;
            DialDigitCount = dialDigitCount;
            DialPoolMin = dialPoolMin;
            DialPoolMax = dialPoolMax;
        }

        // 옛 시그니처 — 입력 형식을 모르는 호출부(UI 에디터 검사·테스트)가 그대로 컴파일되게 남긴다. 형식은 0(미발행).
        public SafeMinigameState(bool isShown, SafeStage stage, int operatorActorId,
            IReadOnlyList<SafeDialGuessRecord> dialRecords, int dialTotalGuessCount, int dialMissCount,
            float barPosition01, float zoneCenter01, float zoneHalfWidth01, int lockStreak,
            float openProgress01, int beepCount)
            : this(isShown, stage, operatorActorId, dialRecords, dialTotalGuessCount, dialMissCount,
                barPosition01, zoneCenter01, zoneHalfWidth01, lockStreak, openProgress01, beepCount, 0, 0, 0)
        {
        }

        public static SafeMinigameState Hidden => default;
    }
}
