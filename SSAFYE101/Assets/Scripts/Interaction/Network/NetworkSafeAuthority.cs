using System;
using Fusion;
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
    //      금고 앞 바닥으로 해방된다. 돈보따리는 장부 컨텍스트에 스스로 등록하므로
    //      (NetworkMoneyBagAuthority.Spawned) 인스펙터 참조 없이 Context에서 읽는다 —
    //      금고와 돈보따리가 둘 다 스폰형이라 프리팹에 서로를 담을 수도 없다.
    //
    // 미니게임 입력(다이얼 추측·자물쇠 시도·연타)의 Host 입구는 권한자 검증을 붙여 열어둔다.
    // 클라이언트에서의 운반은 RPC 수신이 가능해진 뒤 후속 — 지연 도착으로 단계가 이미
    // 지난 요청은 바깥 사건이 원인이므로 던지지 않고 건너뛴다(코어는 순서 위반으로 던진다).
    public sealed class NetworkSafeAuthority : NetworkHoldAuthorityBase, ITrapExclusionZone
    {
        // 설치 금지 영역 — 금고 콜라이더 표면에서 이 여유 안쪽에는 함정을 놓을 수 없다(사용자 확정 2026-09-06 밤).
        [SerializeField] private float _trapExclusionMargin = 0.5f;

        public float TrapExclusionMargin => _trapExclusionMargin;

        // [테스트전용] 금고 미니게임 확정 수치(기획 08-24) — 실값 확정 시 설정 자산으로 이동.
        [SerializeField] private int _dialDigitCount = 4;
        [SerializeField] private int _dialPoolMin = 1;
        [SerializeField] private int _dialPoolMax = 9;
        [SerializeField] private int _dialMissesPerBeep = 3;
        [SerializeField] private int _lockRequiredStreak = 4;
        [SerializeField] private float _openGaugeAmount = 3f;
        // [테스트전용] 실값 미정 — 조작 유효 거리 / 빠루 "3초 홀드".
        [SerializeField] private float _maxInteractDistance = 3f;
        [SerializeField] private float _crowbarHoldSeconds = 3f;
        // 개방 시 돈보따리가 나올 자리(금고 앞) — 프리팹 안의 자식. 비우면 금고 위치.
        [SerializeField] private Transform _moneyBagDropPoint;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host의 진행도가 한다.
        [Networked] public byte StageState { get; private set; }          // SafeStage
        [Networked] public int OperatorActorId { get; private set; }      // 0 = 권한자 없음
        [Networked] public float OpenProgress01 { get; private set; }
        [Networked] public byte DialMissCount { get; private set; }

        public SafeStage Stage => (SafeStage)StageState;

        // "집주인은 금고 미니게임을 조작하거나 금고를 직접 열 수 없다" — 집주인에게는 후보가 아니다(역할 분리 2026-09-06).
        // 안 빼면 금고 옆 문을 열려는 집주인의 E를 금고가 가로챈다.
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole) => requesterRole == PlayerRole.Thief;

        private SafeCrackingProgress _progress;
        private SafeOperationRule _operationRule;
        private CrowbarUseRule _crowbarRule;
        private PlayerRef _operatorRef = PlayerRef.None;

        protected override IHoldInteractionRule CreateRule()
        {
            if (Context == null)
            {
                Debug.LogWarning("[NetworkSafeAuthority] 장부 컨텍스트가 씬에 없다 — 금고가 배선되지 않는다");
                return null;
            }
            SafeCrackingSettings crackingSettings = new SafeCrackingSettings(
                _dialDigitCount, _dialPoolMin, _dialPoolMax,
                _dialMissesPerBeep, _lockRequiredStreak, _openGaugeAmount);
            // 문제(정답 코드)는 Host가 만들고 팀 공유로 지속된다 — 조작자가 바뀌어도 유지.
            _progress = new SafeCrackingProgress(
                crackingSettings, SafeCrackingProgress.CreateSecret(crackingSettings, new System.Random()));
            _operationRule = new SafeOperationRule(
                _progress, Context.Restraints, new SafeOperationSettings(_maxInteractDistance));
            _crowbarRule = new CrowbarUseRule(
                _progress, _operationRule, Context.Restraints,
                new CrowbarSettings(_crowbarHoldSeconds, _maxInteractDistance));
            SyncReplicatedState();
            return _crowbarRule; // 베이스 홀드 = 빠루. 조작 모드는 자체 루프.
        }

        // 같은 E의 분기: 권한자 본인 + 빠루 보유 = 빠루 홀드, 그 외 = 조작 모드 진입 시도.
        // 자격 상세(도둑 전용·미개방·속박 아님 등)는 각 규칙의 판정이 거른다.
        public override void HostInteractPressed(PlayerRef requester)
        {
            if (!HasStateAuthority || Context == null || _operationRule == null)
            {
                return;
            }
            bool isOperator = _operationRule.TryGetOperator(out int operatorId)
                && operatorId == ActorIds.From(requester);
            if (isOperator && (Context.Equipment.GetEquipmentFlags(ActorIds.From(requester)) & EquipmentFlags.Crowbar) != 0)
            {
                base.HostInteractPressed(requester); // 빠루 3초 홀드
                return;
            }

            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return;
            }
            SafeOperationResult result = _operationRule.TryBeginOperation(in snapshot);
            if (result.Allowed)
            {
                _operatorRef = requester;
                SyncReplicatedState();
                return;
            }
            Context.NotifyDenied(requester, InteractionDenial.SafeOperation(result.Reason));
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

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // 빠루 완료 커밋 — "사용이 확정되면 아이템을 소모하고": 소모 통보는 완료 확정 시만.
            if (_crowbarRule.TryCompleteUse(in snapshot))
            {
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
                }
                SyncReplicatedState();
            }
        }

        // --- 미니게임 입력의 Host 입구 (클라 운반은 RPC 수신 후 연결) ---
        // 권한자 검증 + 단계 확인을 어댑터가 한다: 지연 도착으로 단계가 지난 요청은 바깥
        // 사건이 원인이므로 건너뛴다. 코어의 RequireStage는 순서 위반으로 던지는 계약이라
        // 여기서 걸러야 한다.

        public void HostSubmitDialGuess(PlayerRef requester, string guess)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Dial)
            {
                return;
            }
            _progress.SubmitDialGuess(guess);
            SyncReplicatedState();
        }

        public void HostApplyLockAttempt(PlayerRef requester, bool hit)
        {
            if (!IsOperatorRequest(requester) || _progress.Stage != SafeStage.Lock)
            {
                return;
            }
            _progress.ApplyLockAttempt(hit);
            SyncReplicatedState();
        }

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
        }
    }
}
