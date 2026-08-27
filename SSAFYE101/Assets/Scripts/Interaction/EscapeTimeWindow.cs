using System;

namespace GetOut.Interaction
{
    // 탈출 시간 창 — 하수구·자동차 공통.
    // "5분 전에는 어떤 방법으로도 탈출할 수 없다" / "완료 시각이 6분 경찰 도착 시각과
    // 같거나 빠를 때만 성공" — 개방·마감 두 경계가 전부라 설정과 판정을 한 struct에 담는다.
    //
    // 시각은 본게임 경과 시간(초, 준비 시간 제외) 기준이다. 시계의 주인은 아직 없으므로
    // 이 타입은 값을 받아 판정만 한다 — 거리·시야를 직접 재지 않는 것과 같은 이유.
    public readonly struct EscapeTimeWindow : IRuleSettings
    {
        public readonly float OpensAtSeconds;   // GAME_RULES: 본게임 5분(300초)부터 사용 가능
        public readonly float ClosesAtSeconds;  // 본게임 6분(360초) 경찰 도착 — 동시각 완료까지 성공

        public bool IsInitialized => ClosesAtSeconds > OpensAtSeconds; // 생성자를 거쳤으면 항상 참

        public EscapeTimeWindow(float opensAtSeconds, float closesAtSeconds)
        {
            if (opensAtSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(opensAtSeconds), "개방 시각은 음수일 수 없다.");
            }
            if (closesAtSeconds <= opensAtSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(closesAtSeconds), "마감 시각은 개방 시각보다 커야 한다.");
            }

            OpensAtSeconds = opensAtSeconds;
            ClosesAtSeconds = closesAtSeconds;
        }

        // 이 시각에 탈출 상호작용이 허용되는가. 경계는 규칙 문장 그대로 —
        // "5분이 되면 사용 가능"이므로 개방 정각 포함, "같거나 빠를 때만 성공"이므로 마감 정각 포함.
        public HoldDenyReason JudgeAt(float matchElapsedSeconds)
        {
            if (matchElapsedSeconds < OpensAtSeconds)
            {
                return HoldDenyReason.EscapeNotOpen;
            }
            if (matchElapsedSeconds > ClosesAtSeconds)
            {
                return HoldDenyReason.EscapeClosed;
            }
            return HoldDenyReason.None;
        }
    }
}
