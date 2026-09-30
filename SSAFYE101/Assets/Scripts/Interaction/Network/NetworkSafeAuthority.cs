using System;
using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 금고 어댑터 — 한 오브젝트에 세 흐름이 얽힌 최대 조각. 금고 오브젝트에 붙는다.
    //
    //   ① 조작 모드(즉시형 진입 + 자체 틱 루프): E로 권한 예약, 걸리는 시간은 미니게임이
    //      정하므로 홀드 엔진을 쓰지 않는다 — TickOperator가 매 틱 유지/취소/개방을 가른다.
    //   ② 빠루(3초 홀드, 베이스 재사용): "현재 금고 조작 권한을 가진 도둑만" — 같은 E를
    //      권한자+빠루 보유일 때만 홀드로 분기한다(자동차의 탑승/출발과 같은 문법).
    //   ③ 개방 연쇄: 조작 완료든 빠루의 마지막 단계 생략이든, 열리는 순간 돈보따리가
    //      금고 안 바닥으로 해방된다. 돈보따리는 장부 컨텍스트에 스스로 등록하므로
    //      (NetworkMoneyBagAuthority.Spawned) 인스펙터 참조 없이 Context에서 읽는다 —
    //      금고와 돈보따리가 둘 다 스폰형이라 프리팹에 서로를 담을 수도 없다.
    //
    // 미니게임 입력의 Host 입구는 권한자 검증을 붙여 열어둔다. 클라이언트에서의 운반(사용자 확정 2026-09-07, Host 판정):
    //   1단계 다이얼 추측 — 문자열이라 조작자 아바타의 릴레이 RPC(InteractionInputRelay.RequestSafeDialGuess). 형식은 여기서 다시 검사.
    //   2단계 자물쇠(스타포스형 타이밍 바)·3단계 연타 — 스페이스바(Jump 비트)가 Fusion 입력으로 틱에 찍혀 오고, 릴레이가
    //   HostPressMinigameKey(requester, tick)로 배달한다. 2단계는 그 틱의 바 위치(SafeLockBar, Host 틱에 묶인 삼각파)로 Host가
    //   판정하고, 3단계는 양·간격을 Host가 정한다. 클라이언트가 보낸 판정 결과를 믿는 길은 없다.
    // 지연 도착으로 단계가 이미 지난 요청은 바깥 사건이 원인이므로 던지지 않고 건너뛴다(코어는 순서 위반으로 던진다).
    // 결과(추측 기록·연속 카운트·실패음 신호·바 출발 틱·존 중심)는 [Networked]로 전 피어에 복제된다 — UI·Sound가 읽는다.
    public sealed class NetworkSafeAuthority : NetworkHoldAuthorityBase, ITrapExclusionZone
    {
        // 설치 금지 영역 — 금고 콜라이더 표면에서 이 여유 안쪽에는 함정을 놓을 수 없다(사용자 확정 2026-09-06 밤).
        //
        // <b>0.5 → 3.0</b>(사용자 승인 2026-09-21). 0.5 는 「금고에 겹쳐 놓기」만 막았는데, 도둑은
        // 금고 앞에 37~48초를 <b>서서</b> 보내므로 그 둘레가 곧 밭이 된다. 기하로 재 보니 10×10m
        // 방에 동시 설치 16개를 몰아 깔 수 있고(간격 규칙까지 계산해 딱 들어간다) 20m 만 움직여도
        // 기대 접촉이 7개였다 — 시뮬에서 집주인 승률이 90% 로 튀는 구간이다.
        //
        // 3m 고리를 비우면 함정의 값(접근로 통제)은 그대로 살고 「조작하는 동안 계속 밟히는」 구조만
        // 사라진다. <b>설치 지점 탐색 반경(_trapSiteSearchRadius)보다 작아야 한다</b> — 그 반경 밖의
        // 금지 영역은 애초에 후보 목록에 안 들어와 검사되지 않는다.
        [SerializeField] private float _trapExclusionMargin = 3f;

        public float TrapExclusionMargin => _trapExclusionMargin;

        // [테스트전용] 금고 미니게임 확정 수치(기획 08-24) — 실값 확정 시 설정 자산으로 이동.
        [SerializeField] private int _dialDigitCount = 4;
        [SerializeField] private int _dialPoolMin = 1;
        [SerializeField] private int _dialPoolMax = 9;
        [SerializeField] private int _dialMissesPerBeep = 3;
        // 연속 요구는 4 그대로다(사용자 확정 2026-09-18). 2026-09-18 하향은 <b>폭과 속도로만</b> 한다 —
        // 관문의 길이(네 번 연속)는 남기고 한 번 한 번을 쉽게 만드는 쪽이다.
        [SerializeField] private int _lockRequiredStreak = 4;
        [SerializeField] private float _openGaugeAmount = 3f;
        // [테스트전용] 실값 미정 — 조작 유효 거리.
        [SerializeField] private float _maxInteractDistance = 3f;
        // [테스트전용] 3단계 연타 — 탭 1회의 게이지 증가량(게이지 3.0 = 12회)과 탭 최소 간격(틱; 64틱 기준 6 ≈ 초당 10회 상한).
        // 양은 Host가 정한다 — 클라이언트는 "탭했다"만 보낸다. 스크립트 스팸이 한 틱에 게이지를 채우지 못하게(SafeOpenTapRule).
        [SerializeField] private float _openTapAmount = 0.25f;
        [SerializeField] private int _openTapMinIntervalTicks = 6;
        // [테스트전용] 2단계 자물쇠(스타포스형 타이밍 바) — 바 주기(0→1→0), 연속 성공 수별 존 반폭(바 길이 1 기준), 누른 틱 허용 오차.
        // 판정은 Host(SafeLockBar) — 클라이언트는 스페이스바(Jump 비트)로 "눌렀다"만 보낸다(사용자 확정 2026-09-07).
        //
        // 반폭은 연속이 쌓일수록 좁아진다(사용자 확정 2026-09-15). 첫 회는 예전(0.08)보다 넓히고 마지막에 조인다 —
        // 고정 폭일 때는 침착한 플레이어의 회당 성공률이 99.9%라 관문이 아니었다. 허용 오차가 난이도의 하한이라
        // (앞뒤 틱을 훑으므로 반폭 0에서도 ±오차만큼은 맞는다) 곡선과 함께 2틱에서 1틱으로 내렸다.
        //
        // ★ 2026-09-18 하향(사용자 플레이 "좀 어려움"). <b>연속 요구 4 는 건드리지 않고</b> 폭과 속도만 내렸다.
        //     주기   1.6 → 1.8    바가 느려져 같은 폭이 시간으로는 넓어진다
        //     반폭   0.10·0.08·0.06·0.045 → 0.13·0.11·0.09·0.075
        //   곡선 모양(뒤로 갈수록 좁아짐)은 그대로 두고 네 칸을 통째로 올렸다 — 마지막 칸이 특히
        //   가혹했다(0.045 는 허용 오차 ±1틱이 없으면 거의 못 맞추는 폭이다).
        //
        // ★ 2026-09-21 <b>하향분의 딱 절반을 되돌린다</b>(사용자 요청).
        //     주기   1.8 → 1.7                      (하향 전 1.6 과의 한가운데)
        //     반폭   0.13·0.11·0.09·0.075 → 0.115·0.096·0.076·0.061
        //
        //   난이도를 재는 자리는 폭이 아니라 <b>존 안에 머무는 시간</b>이다 — 바가 한 주기에 0→1→0 을
        //   한 번 도므로, 한 번 지날 때 존 안에 있는 시간이 <b>반폭 × 주기</b>다. 폭만 보면 주기를 함께
        //   바꿨을 때 실제로 얼마나 어려워졌는지 알 수 없다.
        //
        //   그 시간으로 네 칸을 전부 정확히 가운데에 놓았다(단위 초).
        //     칸      하향 전   하향 후   지금
        //     1회차   0.160     0.234     0.196
        //     2회차   0.128     0.198     0.163
        //     3회차   0.096     0.162     0.129
        //     4회차   0.072     0.135     0.104
        //
        //   허용 오차 1틱은 그대로 둔다 — 그것이 난이도의 하한이라 같이 내리면 곡선이 아니라 벽이 된다.
        [SerializeField] private float _lockBarPeriodSeconds = 1.7f;
        [SerializeField] private float[] _lockZoneHalfWidths01 = { 0.115f, 0.096f, 0.076f, 0.061f };
        [SerializeField] private int _lockPressToleranceTicks = 1;

        // <b>시도 사이에 한 박자 쉬고 출발한다</b>(2026-09-21).
        //
        // 바 출발 틱·존 중심·존 반폭은 Host 가 정하는 복제값이고 <b>클라이언트가 예측하지 못한다</b> —
        // 중심은 Host 의 난수라 같은 값을 미리 계산할 방법이 없다. 그래서 시도 직후 바를 곧바로 다시
        // 출발시키면, 클라이언트는 왕복 지연 동안 <b>옛 존·옛 위상</b>의 바를 보면서 누르고 Host 는 이미
        // 바뀐 존으로 판정한다. 호스트만 즉시 바뀌므로 호스트가 유리한 비대칭이 된다.
        //
        // 출발을 이만큼 미루면 그 지연이 통째로 이 틈에 들어간다 — 바가 실제로 움직이기 시작할 때는
        // 새 값이 이미 모든 피어에 도착해 있다. Position01 은 출발 전 틱에 0 을 돌려주므로 그동안 바는
        // 출발선에 서 있고, 그 사이의 입력은 판정하지 않고 버린다(정지한 바를 누른 것을 실수로 셀 수 없다).
        [SerializeField, Min(0f)] private float _lockBarArmDelaySeconds = 0.3f;
        // 개방 시 돈이 나올 자리 — 프리팹 안의 자식으로 금고 내부 바닥 한가운데에 둔다(안쪽 바닥 윗면, 좌우·앞뒤 중앙).
        // 미운반 상태의 돈 더미는 이 자리를 밑면 한가운데로 삼아 쌓인다(MoneyBag 프리팹의 UntouchedView).
        // 비우면 금고 위치 — 그러면 더미가 바닥 아래로 절반 잠긴다.
        [SerializeField] private Transform _moneyBagDropPoint;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host의 진행도가 한다.
        [Networked] public byte StageState { get; private set; }          // SafeStage
        [Networked] public int OperatorActorId { get; private set; }      // 0 = 권한자 없음
        // 발견 — 이 금고를 처음 조작한 도둑의 액터 ID(0 = 미발견). Host가 첫 조작 진입에서 한 번만
        // 찍고(금고당 1회) 다시 0으로 돌리지 않는다. 복제값이라 전 피어가 읽어, 각 피어의 Render가
        // 0→발견 전이를 감지해 다른 도둑의 HUD 공지로 흘린다(SafeDiscoveryFeed).
        [Networked] public int DiscoveredByActorId { get; private set; }
        [Networked] public float OpenProgress01 { get; private set; }
        [Networked] public byte DialMissCount { get; private set; }
        // 다이얼 추측 기록(최근 DialHistoryCapacity개, SafeDialHistoryCodec으로 접음) — "추측 기록 UI 필수". 교대한 다음
        // 조작자가 이어받는 도둑팀 공유 상태라 전 피어가 읽는다. 넘치면 오래된 것부터 버린다(DialTotalGuessCount는 계속 센다).
        public const int DialHistoryCapacity = 32;
        [Networked, Capacity(DialHistoryCapacity)] private NetworkArray<long> DialHistoryState { get; }

        // 자리별 판정(스트라이크·볼 마스크)을 기록과 같은 인덱스로 싣는다. 코덱의 long 한 칸에는
        // 자릿수·스트라이크·볼이 이미 접혀 있어 마스크를 더할 자리가 없다.
        [Networked, Capacity(DialHistoryCapacity)] private NetworkArray<int> DialVerdictState { get; }
        [Networked] public byte DialRecordCount { get; private set; }
        [Networked] public byte DialTotalGuessCount { get; private set; }
        // 2단계 연속 성공 카운트(조작 일시 상태 — 취소·교대 시 0) — 게이지 UI용.
        [Networked] public byte LockStreakState { get; private set; }
        // 실패음 신호 — 미니게임 안 실수(다이얼 누적 미스 3회마다·자물쇠 미스마다)에만 1씩 는다. 값이 바뀔 때 한 번 재생한다
        // (Sound, 금고 위치의 큰 공간 음향). 취소·거리 이탈·피격은 세지 않는다("키 해제, 피격, 거리 이탈 등으로 조작이
        // 취소된 경우에는 실패음을 재생하지 않는다").
        [Networked] public byte BeepCount { get; private set; }
        // 2단계 타이밍 바 — 바 출발 틱과 이번 시도의 존 중심. UI는 SafeLockBar.Position01(Runner.Tick, LockBarStartTick, Runner.TickRate,
        // LockBarPeriodSeconds)로 바를 그리고 존은 [center ± LockZoneHalfWidth01]. 시도마다(성공·실수) 바가 다시 출발하고 존이 바뀐다.
        [Networked] public int LockBarStartTick { get; private set; }
        [Networked] public float LockZoneCenter01 { get; private set; }
        // 이번 시도의 존 반폭. <b>상수가 아니라 복제값인 이유</b>: 연속 수에 따라 시도마다 달라지므로, 클라이언트가
        // 설정에서 같은 값을 다시 계산할 수 없다(설정 배열은 Host 안에만 있고 연속 수는 한 틱 어긋날 수 있다).
        // UI가 그린 폭과 Host가 판정한 폭이 반드시 같아야 하므로 값 하나를 그대로 내려보낸다.
        [Networked] public float LockZoneHalfWidth01 { get; private set; }

        public float LockBarPeriodSeconds => _lockBarPeriodSeconds;

        // 이 피어의 현재 틱에서 바 위치(0~1) — UI용.
        public float LockBarPosition01 =>
            Runner != null ? SafeLockBar.Position01(Runner.Tick, LockBarStartTick, Runner.TickRate, _lockBarPeriodSeconds) : 0f;

        public SafeStage Stage => (SafeStage)StageState;

        // 조작 화면을 UI가 읽는 자리로 흘린다(모든 피어, 매 프레임). 조작 권한자 피어에서만 IsShown이 참이다.
        //
        // 어댑터 값을 그대로 넘기지 않는 이유는 SafeMinigameState 주석에 있다 — 바 위치는 Fusion 틱에서
        // 나오므로 여기서 계산해 결과만 내고, 추측 기록은 함수 호출이라 스냅샷으로 접는다.
        public override void Render()
        {
            if (Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                return;
            }
            int localActor = ActorIds.From(Runner.LocalPlayer);
            // 발견 배너 신호 — 이 금고가 처음 조작되는 순간을 각 피어가 스스로 감지해 도둑 HUD 공지로
            // 흘린다. 첫 관찰은 기준만 잡는다(int.MinValue → 현재값): 발견 뒤 늦게 합류한 피어가 이미
            // 발견된 금고를 보고 헛알림을 내지 않게 한다. 그 뒤 0→발견 전이만 한 번 발행한다.
            if (_lastSeenDiscoveredBy == int.MinValue)
            {
                _lastSeenDiscoveredBy = DiscoveredByActorId;
            }
            else if (DiscoveredByActorId != 0 && _lastSeenDiscoveredBy == 0)
            {
                _lastSeenDiscoveredBy = DiscoveredByActorId;
                // "다른 도둑에게만" — 발견자 본인 피어에는 배너를 띄우지 않는다. 로컬 액터 판정을
                // Runner를 아는 여기서 하므로, 알림 소스는 로컬 액터를 몰라도 된다.
                if (DiscoveredByActorId != localActor)
                {
                    SafeDiscoveryFeed.Publish(gameObject.scene.handle, DiscoveredByActorId);
                }
            }
            bool mine = OperatorActorId != 0 && OperatorActorId == localActor;
            if (!mine)
            {
                // 내가 띄운 화면만 내린다. 무조건 지우면 다른 금고가 쓰고 있는 화면을 뺏는다 —
                // 금고는 씬에 여럿이고 Render는 전부 돈다.
                if (_showingMine)
                {
                    SafeMinigameFeed.Clear(gameObject.scene.handle);
                    _showingMine = false;
                }
                return;
            }
            _showingMine = true;
            _dialSnapshot.Clear();
            for (int i = 0; i < DialRecordCount; i++)
            {
                if (TryGetDialRecord(i, out SafeDialGuessRecord record))
                {
                    _dialSnapshot.Add(record);
                }
            }
            // 1단계 입력 형식은 설정에서 흘린다 — UI 가 자릿수·풀을 상수로 추정하면 설정과 어긋나도 조용히 틀린다.
            SafeMinigameFeed.Publish(gameObject.scene.handle, new SafeMinigameState(
                true, Stage, OperatorActorId,
                _dialSnapshot, DialTotalGuessCount, DialMissCount,
                LockBarPosition01, LockZoneCenter01, LockZoneHalfWidth01, LockStreakState,
                OpenProgress01, BeepCount,
                _crackingSettings.DialDigitCount, _crackingSettings.DialPoolMin, _crackingSettings.DialPoolMax));
        }

        // 매 프레임 새로 만들지 않으려고 들고 있는다 — 목록은 발행 시점의 스냅샷이다.
        private readonly List<SafeDialGuessRecord> _dialSnapshot = new List<SafeDialGuessRecord>();

        // 이 금고가 지금 내 화면을 쓰고 있는가 — 놓을 때 내가 띄운 것만 내리려고 든다.
        private bool _showingMine;

        // 이 피어가 마지막으로 본 발견자(복제값 DiscoveredByActorId의 추적). int.MinValue = 아직 첫
        // Render 전. 0→발견 전이를 한 번만 발행하기 위한 것이고, 첫 관찰은 현재값을 기준으로만 삼는다.
        private int _lastSeenDiscoveredBy = int.MinValue;

        // 복제된 추측 기록 한 줄(0 = 가장 오래된 것). UI가 목록을 그린다.
        public bool TryGetDialRecord(int index, out SafeDialGuessRecord record)
        {
            if (index < 0 || index >= DialRecordCount)
            {
                record = default;
                return false;
            }
            SafeDialGuessRecord packed = SafeDialHistoryCodec.Unpack(DialHistoryState[index]);
            // 자리별 판정을 같은 인덱스에서 꺼내 붙인다 — 코덱은 개수까지만 안다.
            int verdict = DialVerdictState[index];
            record = new SafeDialGuessRecord(packed.Guess, packed.Strikes, packed.Balls,
                verdict & 0xFFFF, (verdict >> VerdictBits) & 0xFFFF);
            return true;
        }

        // <b>열린 금고는 돈을 집는 창구가 된다.</b> 그래서 십자선 이름표도 그때부터 돈보따리다.
        //
        // 돈은 금고 <b>안쪽 바닥</b>에 쌓인다(_moneyBagDropPoint). 그런데 금고 몸체 콜라이더는 구멍 없는
        // 상자라 조준 광선이 금고에서 끊긴다 — 돈보따리 자체를 겨눌 길이 물리적으로 없다.
        // 열린 금고를 후보에서 빼 봤더니 이번엔 금고가 <b>막는 물체</b>가 되어 십자선이 아무것도 못 물었다
        // (하네스 실측: 십자선 None, Input:NoTarget). 그래서 금고가 그 E를 대신 받아 넘긴다.
        //
        // 금고 안의 돈이 남아 있는 동안만이다. 한 번 들렸다 놓인 돈은 제 실물이 바깥에 있으므로
        // 돈보따리 어댑터가 직접 받는다.
        public override InteractableKind Interactable =>
            Stage == SafeStage.Opened ? InteractableKind.MoneyBag : InteractableKind.Safe;

        // 돈보따리로 답할 때는 식별값도 돈보따리의 것(0)으로 낸다 — 이름표와 번호가 다른 물건을
        // 가리키면 UI 가 둘을 짝지을 수 없다.
        public override int InteractableId =>
            Stage == SafeStage.Opened ? 0 : base.InteractableId;

        // "집주인은 금고 미니게임을 조작하거나 금고를 직접 열 수 없다" — 집주인에게는 후보가 아니다(역할 분리 2026-09-06).
        // 안 빼면 금고 옆 문을 열려는 집주인의 E를 금고가 가로챈다.
        //
        // <b>열린 뒤에는 그 제한이 뒤집힌다.</b> 남은 일이 "안의 돈을 집는 것" 하나뿐이고 그것은
        // "금고가 열린 뒤에는 집주인과 도둑 모두 돈보따리를 획득할 수 있다"라 역할을 안 가린다.
        // 돈이 나간 뒤에는 남은 일이 없으니 후보에서 빠진다 — 빈 금고가 옆 문의 E를 가로채지 않게.
        //
        // 단계도 돈의 자리도 복제값에서 읽는다. 후보 판정은 각 피어의 십자선도 하는 질문이라
        // Host 전용 상태로는 답할 수 없다.
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole) =>
            Stage == SafeStage.Opened ? HoldsUntouchedMoney : requesterRole == PlayerRole.Thief;

        // 금고 안에 손 타지 않은 돈이 그대로 있는가. 한 번이라도 운반되면(한 방향 래치) 실물이
        // 금고 밖으로 나온 것이라 이 창구는 닫힌다 — 표시(MoneyBagCarryView)가 보따리 형태로
        // 바뀌는 조건과 같은 값을 본다.
        private bool HoldsUntouchedMoney
        {
            get
            {
                NetworkMoneyBagAuthority moneyBag = Context != null ? Context.MoneyBagAuthority : null;
                return moneyBag != null && !moneyBag.HasBeenCarried
                       && moneyBag.Location == MoneyBagLocation.OnGround;
            }
        }

        private SafeCrackingProgress _progress;
        private SafeCrackingSettings _crackingSettings;
        private int _lastOpenTapTick = -1;
        private SafeLockBarSettings _lockBarSettings;
        private readonly System.Random _lockZoneRandom = new System.Random();
        private SafeOperationRule _operationRule;
        private CrowbarUseRule _crowbarRule;
        private PlayerRef _operatorRef = PlayerRef.None;

        // 1단계 입력 형식(자릿수·풀)은 순수 인스펙터 값이라 <b>모든 피어</b>가 스스로 채운다. 규칙을 만드는
        // CreateRule 은 Host 에서만 돌아, 조작자가 클라이언트면 Render 가 0,0,0 을 흘리고 UI 는 상수
        // (SafeDialRules.Fallback*)로 물러났다 — 인스펙터와 상수가 같은 동안만 맞는 우연이었고, 어긋나면
        // 클라이언트는 틀린 형식으로 거르고 Host 는 진짜 형식으로 버려 거부 통지도 없이 조용히 안 먹는다.
        // 문제(정답)·규칙은 그대로 Host 몫이다.
        public override void Spawned()
        {
            _crackingSettings = BuildCrackingSettings();
            base.Spawned();
        }

        // 내려갈 때 내 미니게임 패널을 걷는다. 조작 중에 판이 끝나면(파티 복귀·세션 종료) Render 의 정리가
        // 못 돌고, 멀티피어에서는 러너 씬 핸들이 다음 판에도 같아 새 금고가 뜰 때까지 죽은 패널이 남는다.
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_showingMine)
            {
                SafeMinigameFeed.Clear(gameObject.scene.handle);
                _showingMine = false;
            }
            base.Despawned(runner, hasState);
        }

        private SafeCrackingSettings BuildCrackingSettings() => new SafeCrackingSettings(
            _dialDigitCount, _dialPoolMin, _dialPoolMax,
            _dialMissesPerBeep, _lockRequiredStreak, _openGaugeAmount);

        protected override IHoldInteractionRule CreateRule()
        {
            if (Context == null)
            {
                Debug.LogWarning("[NetworkSafeAuthority] 장부 컨텍스트가 씬에 없다 — 금고가 배선되지 않는다");
                return null;
            }
            SafeCrackingSettings crackingSettings = BuildCrackingSettings();
            _crackingSettings = crackingSettings;
            _lockBarSettings = new SafeLockBarSettings(_lockBarPeriodSeconds, _lockZoneHalfWidths01, _lockPressToleranceTicks);
            // 문제(정답 코드)는 Host가 만들고 팀 공유로 지속된다 — 조작자가 바뀌어도 유지.
            _progress = new SafeCrackingProgress(
                crackingSettings, SafeCrackingProgress.CreateSecret(crackingSettings, new System.Random()));
            _operationRule = new SafeOperationRule(
                _progress, Context.Restraints, new SafeOperationSettings(_maxInteractDistance));
            _crowbarRule = new CrowbarUseRule(
                _progress, _operationRule, Context.Restraints,
                new CrowbarSettings(_maxInteractDistance));
            SyncReplicatedState();
            // 금고에는 홀드형 기믹이 없다 — 빠루는 즉시형이고 조작 모드는 자체 루프다.
            // 베이스는 규칙이 null이면 홀드 요청을 전부 무시한다.
            return null;
        }

        // E 하나로 끝난다: 조작 권한이 없으면 먼저 잡고, 손에 빠루를 들었으면 그 자리에서 쓴다.
        //
        // 순서가 규칙이다. "현재 금고 조작 권한을 가진 도둑만 빠루와 락픽을 사용할 수 있다"라
        // 권한이 먼저다. 그런데 조작에 들어가면 미니게임 화면이 뜨고 UI가 입력 포커스를 잡으므로
        // <b>두 번째 E가 오지 않는다</b> — 그래서 같은 E 안에서 이어 붙인다(사용자 확정 2026-09-10).
        //
        // 빠루를 "손에 들었을 때만" 쓴다. 보유만으로 갈랐더니 빠루를 가진 도둑은 금고를 손으로
        // 풀 길이 없었다 — 손 전환(숫자키)이 곧 "빠루를 쓸까 말까"의 선택이 된다.
        // 자격 상세(도둑 전용·미개방·속박 아님 등)는 각 규칙의 판정이 거른다.
        public override void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || Context == null || _operationRule == null)
            {
                return;
            }
            // 열린 금고의 E는 조작이 아니라 <b>안의 돈 집기</b>다. 판정도 거절 사유도 돈보따리 쪽
            // 한 곳에서 나오게 그대로 넘긴다 — 여기서 미리 거르면 사유가 두 곳에서 나온다.
            if (Stage == SafeStage.Opened)
            {
                NetworkMoneyBagAuthority moneyBag = Context.MoneyBagAuthority;
                if (moneyBag != null)
                {
                    moneyBag.HostInteractPressed(requester);
                }
                return;
            }
            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return;
            }
            bool isOperator = _operationRule.TryGetOperator(out int operatorId)
                && operatorId == ActorIds.From(requester);
            if (!isOperator)
            {
                SafeOperationResult result = _operationRule.TryBeginOperation(in snapshot);
                if (!result.Allowed)
                {
                    Context.NotifyDenied(requester, InteractionDenial.SafeOperation(result.Reason));
                    return;
                }
                _operatorRef = requester;
                // 발견 래치 — 이 금고가 처음 조작되는 순간을 금고당 한 번만 찍는다. 교대·재진입은
                // 이미 0이 아니라 다시 찍지 않는다(빠루로 곧장 열려도 진입이 먼저라 여기서 잡힌다).
                if (DiscoveredByActorId == 0)
                {
                    DiscoveredByActorId = ActorIds.From(requester);
                }
                if (_progress.Stage == SafeStage.Lock)
                {
                    HostRestartLockBar(); // 교대·재진입 — 새 조작자는 새 바·새 존으로 시작한다
                }
            }
            if (Context.GetHeldItem(requester) == HeldItemKind.Crowbar)
            {
                HostUseCrowbar(requester, in snapshot);
            }
            SyncReplicatedState();
        }

        // 빠루 사용 확정 — 즉시형이라 판정과 커밋이 한 자리다.
        // "빠루와 락픽은 Host가 지정된 금고 단계의 생략 성공을 확정한 뒤 보유 수량 하나를 소모한다."
        private void HostUseCrowbar(PlayerRef requester, in ActorSnapshot snapshot)
        {
            HoldRuleVerdict verdict = _crowbarRule.CanUse(in snapshot);
            if (!verdict.Allowed)
            {
                // "눌렀는데 아무 일도 없다"를 사유로 돌려준다. 조작 진입은 이미 됐으므로 되돌리지 않는다 —
                // 빠루를 못 쓴 것이지 금고를 못 연 것이 아니다.
                Context.NotifyDenied(requester, InteractionDenial.HoldBegin(verdict.Reason));
                return;
            }
            if (!_crowbarRule.TryCompleteUse(in snapshot))
            {
                return;
            }
            if (!Context.Equipment.TryConsume(snapshot.ActorId, EquipmentKind.Crowbar))
            {
                Debug.LogWarning("[NetworkSafeAuthority] 빠루 소모 실패 — 보유 배선이 어긋났다");
            }
            // 마지막 단계를 생략했다면 그 자리에서 개방이다. 권한도 여기서 놓는다 — 놓지 않으면
            // 다음 틱 TickOperator가 Completed로 개방 연쇄를 한 번 더 부른다(멱등이라 무해하지만
            // 두 번 부를 이유가 없다).
            if (_progress.IsOpened)
            {
                _operationRule.ReleaseOperation(snapshot.ActorId);
                _operatorRef = PlayerRef.None;
                OnSafeOpened();
                return;
            }
            // 생략한 다음 단계로 곧장 들어가지 않는다 — 권한을 놓아 <b>E 를 한 번 더</b> 받는다
            // (사용자 결정 2026-09-18). 한 번의 E 가 「조작 진입 + 빠루 사용 + 다음 단계 시작」까지
            // 이어지면, 빠루를 쓴 순간 이미 2단계 바가 돌고 있어 준비할 틈이 없었다.
            //
            // 놓아도 생략한 단계는 남는다 — 진행도(SafeCrackingProgress)는 금고 것이지 조작자 것이
            // 아니다. 다시 들어오면 그 다음 단계부터이고, 2단계면 재진입이 새 바·새 존을 뽑는다.
            _operationRule.ReleaseOperation(snapshot.ActorId);
            _operatorRef = PlayerRef.None;
        }

        // 조작 모드 이탈 — 이탈 입력(우클릭 등)은 미배정이라 입구만 선개방. 피격·넉백 사건도
        // 같은 입구를 쓴다(원문이 두 경우에 같은 처리를 요구) — 컨텍스트의 HostCancelActorActions가
        // 무기 명중·함정 발동 직후 부른다. 조작자가 아니면 멱등 무시.
        public bool HostRequestReleaseOperation(PlayerRef requester)
        {
            if (!HasStateAuthority || _operationRule == null)
            {
                return false;
            }
            bool released = _operationRule.ReleaseOperation(ActorIds.From(requester));
            if (released)
            {
                _operatorRef = PlayerRef.None;
                SyncReplicatedState();
            }
            return released;
        }

        public override void FixedUpdateNetwork()
        {
            base.FixedUpdateNetwork(); // 빠루 홀드 생명주기
            TickOperation();
        }

        private void TickOperation()
        {
            if (!HasStateAuthority || _operationRule == null || !_operationRule.HasOperator)
            {
                return;
            }
            // 조작자의 스냅샷으로 매 틱 재검증 — 거리 이탈·상태이상·속박이 취소를 만든다.
            // 스냅샷 구성 실패(역할 소실 등)는 자격 상실과 같은 처리로 해제한다.
            if (!TryBuildSnapshot(_operatorRef, out ActorSnapshot snapshot))
            {
                _operationRule.ReleaseOperation(ActorIds.From(_operatorRef));
                _operatorRef = PlayerRef.None;
                SyncReplicatedState();
                return;
            }
            SafeOperationTickResult tick = _operationRule.TickOperator(in snapshot, out _);
            switch (tick)
            {
                case SafeOperationTickResult.Completed:
                    _operatorRef = PlayerRef.None;
                    OnSafeOpened();
                    SyncReplicatedState();
                    break;
                case SafeOperationTickResult.Cancelled:
                    // 취소 사유 통지는 RPC 후속 — 지금은 상태 복제로만 드러난다.
                    _operatorRef = PlayerRef.None;
                    SyncReplicatedState();
                    break;
                default:
                    SyncReplicatedState(); // 게이지·미스 진행 반영
                    break;
            }
        }

        // 금고에는 홀드형 기믹이 없다(빠루가 즉시형이 되면서 사라졌다). CreateRule이 null을
        // 돌려주므로 베이스가 홀드를 시작하지 않고, 따라서 여기는 불리지 않는다.
        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
        }

        // --- 미니게임 입력의 Host 입구 (릴레이 RPC 3종이 배달한다) ---
        // 권한자 검증 + 단계 확인을 어댑터가 한다: 지연 도착으로 단계가 지난 요청은 바깥
        // 사건이 원인이므로 건너뛴다. 코어의 RequireStage는 순서 위반으로 던지는 계약이라
        // 여기서 걸러야 한다. 거부 통지는 없다 — 권한자가 아닌 요청은 UI가 먼저 막고, 나쁜 형식도 UI가 먼저 거른다.

        public void HostSubmitDialGuess(PlayerRef requester, string guess)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Dial)
            {
                return;
            }
            // 클라이언트가 만든 문자열은 믿지 않는다 — 코어는 나쁜 형식에 던지므로 여기서 걸러 버린다.
            if (!SafeCrackingProgress.IsValidCode(in _crackingSettings, guess))
            {
                return;
            }
            SafeDialResult result = _progress.SubmitDialGuess(guess);
            AppendDialRecord(_progress.DialHistory[_progress.DialHistory.Count - 1]);
            if (result.BeepEmitted)
            {
                BeepCount++;
            }
            if (result.Solved)
            {
                HostRestartLockBar(); // 2단계 진입 — 바 출발
            }
            SyncReplicatedState();
        }

        // 미니게임 키(스페이스바 = Jump 비트) — 릴레이가 입력 틱과 함께 배달한다. 2단계면 그 틱의 바 위치로 판정, 3단계면 연타 탭.
        // 입력은 틱에 찍혀 오므로 RPC 도착 시각보다 정확하다 — 클라이언트가 보낸 hit를 믿지 않는다(사용자 확정 2026-09-07).
        public void HostPressMinigameKey(PlayerRef requester, int pressTick)
        {
            if (!IsOperatorRequest(requester))
            {
                return;
            }
            switch (_progress.Stage)
            {
                case SafeStage.Lock:
                    if (pressTick < LockBarStartTick)
                    {
                        return;   // 아직 출발 전 — 멈춰 선 바를 누른 것은 시도가 아니다(위 한 박자 주석)
                    }
                    bool hit = SafeLockBar.Judge(pressTick, LockBarStartTick, Runner.TickRate, in _lockBarSettings,
                        LockZoneCenter01, LockZoneHalfWidth01);
                    HostApplyLockAttempt(requester, hit);
                    break;
                case SafeStage.Open:
                    HostTapOpen(requester);
                    break;
            }
        }

        // 시도마다 바를 다시 출발시키고 존을 새로 뽑는다(스타포스: 매 시도 존 위치가 다르다).
        private void HostRestartLockBar()
        {
            // 한 박자 뒤에 출발한다 — 위 _lockBarArmDelaySeconds 주석이 이유다.
            LockBarStartTick = Runner.Tick + Mathf.RoundToInt(_lockBarArmDelaySeconds * Runner.TickRate);
            // 반폭부터 정하고 그 반폭으로 중심을 뽑는다 — 중심 추첨 범위가 반폭에 달려 있다(반환점 배제).
            // 연속 수는 이 호출 시점의 값이다: 시도 처리(ApplyLockAttempt) 뒤에 부르므로 다음 시도의 난이도가 된다.
            LockZoneHalfWidth01 = _lockBarSettings.ZoneHalfWidthAt(_progress != null ? _progress.LockStreak : 0);
            LockZoneCenter01 = SafeLockBar.RandomZoneCenter(_lockZoneRandom, LockZoneHalfWidth01);
        }

        public void HostApplyLockAttempt(PlayerRef requester, bool hit)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Lock)
            {
                return;
            }
            SafeLockResult result = _progress.ApplyLockAttempt(hit);
            if (result.BeepEmitted)
            {
                BeepCount++;
            }
            if (!result.Unlocked)
            {
                HostRestartLockBar(); // 다음 시도 — 새 바·새 존
            }
            SyncReplicatedState();
        }

        // 3단계 연타 한 번 — 양(_openTapAmount)·간격(_openTapMinIntervalTicks)은 Host 설정이 정한다. 간격 미만의 탭은 버린다.
        public void HostTapOpen(PlayerRef requester)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Open)
            {
                return;
            }
            int tick = Runner.Tick;
            if (!SafeOpenTapRule.CanTap(_lastOpenTapTick, tick, _openTapMinIntervalTicks))
            {
                return;
            }
            _lastOpenTapTick = tick;
            HostAddOpenProgress(requester, _openTapAmount);
        }

        private void AppendDialRecord(in SafeDialGuessRecord record)
        {
            long packed = SafeDialHistoryCodec.Pack(in record);
            // 자리별 판정은 코덱에 넣지 않고 따로 싣는다 — long 한 칸에 자릿수·스트라이크·볼까지
            // 이미 접혀 있어 마스크 둘(각 10비트)을 더할 자리가 없다. 같은 인덱스를 쓰므로
            // 기록과 짝이 어긋나지 않는다.
            int verdict = PackVerdict(record.StrikeMask, record.BallMask);
            if (DialRecordCount >= DialHistoryCapacity)
            {
                for (int i = 1; i < DialHistoryCapacity; i++)
                {
                    DialHistoryState.Set(i - 1, DialHistoryState[i]);
                    DialVerdictState.Set(i - 1, DialVerdictState[i]);
                }
                DialHistoryState.Set(DialHistoryCapacity - 1, packed);
                DialVerdictState.Set(DialHistoryCapacity - 1, verdict);
                return;
            }
            DialHistoryState.Set(DialRecordCount, packed);
            DialVerdictState.Set(DialRecordCount, verdict);
            DialRecordCount++;
        }

        // 마스크 둘을 int 한 칸에 — 아래 절반이 스트라이크, 위 절반이 볼이다.
        // 자릿수는 숫자 풀(0~9) 크기 이하라 최대 10 이므로 16비트씩이면 남는다.
        private const int VerdictBits = 16;

        private static int PackVerdict(int strikeMask, int ballMask) =>
            (strikeMask & 0xFFFF) | ((ballMask & 0xFFFF) << VerdictBits);

        public void HostAddOpenProgress(PlayerRef requester, float amount)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Open)
            {
                return;
            }
            _progress.AddOpenProgress(amount);
            if (_progress.IsOpened)
            {
                // 조작자의 손으로 열렸다 — 다음 틱의 Completed를 기다리지 않고 즉시 연쇄.
                _operationRule.ReleaseOperation(ActorIds.From(requester));
                _operatorRef = PlayerRef.None;
                OnSafeOpened();
            }
            SyncReplicatedState();
        }

        private bool IsOperatorRequest(PlayerRef requester)
        {
            return HasStateAuthority
                && _operationRule != null
                && _operationRule.TryGetOperator(out int operatorId)
                && operatorId == ActorIds.From(requester);
        }

        // "금고가 한 번 열리면 다시 잠기지 않으며" — 개방의 연쇄는 돈보따리 해방 하나다.
        private void OnSafeOpened()
        {
            NetworkMoneyBagAuthority moneyBag = Context != null ? Context.MoneyBagAuthority : null;
            if (moneyBag == null)
            {
                Debug.LogWarning("[NetworkSafeAuthority] 컨텍스트에 등록된 돈보따리가 없다 — 돈보따리가 스폰되지 않았다");
                return;
            }
            Vector3 dropPoint = _moneyBagDropPoint != null ? _moneyBagDropPoint.position : transform.position;
            moneyBag.HostReleaseFromSafe(dropPoint);
        }

        private void SyncReplicatedState()
        {
            StageState = (byte)_progress.Stage;
            OperatorActorId = _operationRule.TryGetOperator(out int operatorId) ? operatorId : 0;
            OpenProgress01 = _progress.OpenProgress01;
            DialMissCount = (byte)Mathf.Min(_progress.DialMissCount, byte.MaxValue);
            DialTotalGuessCount = (byte)Mathf.Min(_progress.DialHistory.Count, byte.MaxValue);
            LockStreakState = (byte)Mathf.Min(_progress.LockStreak, byte.MaxValue);
        }
    }
}
