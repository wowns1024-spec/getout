// PlayerBgmReporter.cs — Assets/Scripts/Player/
using Fusion;
using GetOut.Core;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Player
{
    /// BGM 상태 판정 (-481). 로컬 아바타에서만 돌며 국면·금고·전투를 한 값으로 합쳐 LocalBgm 에
    /// 게시한다. 재생은 씬의 BgmPlayer 가 한다 — 이쪽은 곡을 모른다.
    ///
    /// 우선순위는 국면에 따라 갈린다 — 탈출·종료는 국면이 전부를 덮고, 준비·침입에서는
    /// 「금고 &gt; 전투 &gt; 국면」이다. 이유는 TryComputeState 주석에.
    ///
    /// <b>왜 PlayerHealthController 가 아니라 별도 컴포넌트인가.</b> 그쪽이 OnDamaged 를 이미
    /// 들고 있어 끌리지만, 두 가지가 다르다. 하나, Health 는 <c>[Networked]</c> 7필드를 쥔
    /// <b>권한 쪽 장부</b>고 이건 로컬 연출이라 복제 상태가 하나도 없다 — 같은 클래스에 두면
    /// BGM 규칙(3초 3회·25초·우선순위)을 손댈 때마다 체력 권한 코드를 건드리게 된다.
    /// 둘, 전투 판정에 <see cref="IInteractionStateQuery.AttackSequence"/> 가 필요한데 체력 장부가
    /// 공격 순번을 읽을 이유가 없다. 대신 치르는 값은 프리팹에 컴포넌트 하나를 더 붙이는 것뿐이다.
    ///
    /// 게시자는 피어당 하나여야 하므로 남의 아바타에서는 아무것도 하지 않는다.
    public class PlayerBgmReporter : NetworkBehaviour
    {
        // 전투 판정 수치 (-481). 프리팹마다 달라야 할 이유가 없어 상수로 둔다 —
        // SerializeField 로 두면 배선 누락으로 0 이 되어 「항상 전투」나 「영영 비전투」가 된다.
        private const float CombatWindowSeconds = 3f;    // 이 안에
        private const int CombatEventCount = 3;          // 이만큼 쌓이면 전투
        private const float CombatCalmSeconds = 25f;     // 마지막 사건 뒤 이만큼 조용하면 해제

        private PlayerHealthController health;
        private IInteractionStateQuery interaction;

        private int mySceneHandle;   // 파괴 후 gameObject 접근은 NRE (-306)
        private bool isLocalAvatar;  // Spawned에서 한 번 계산

        private byte lastAttackSequence;

        // 최근 사건 시각 링 버퍼 — 임계 횟수만큼만 남기면 되므로 이 길이로 충분하다.
        // head 는 다음에 덮어쓸 칸이자 곧 「가장 오래된 사건」이다.
        private readonly float[] recentEvents = new float[CombatEventCount];
        private int recentHead;
        private int recentCount;
        private float lastEventTime;
        private bool inCombat;

        private BgmState lastPublished;
        private bool hasPublished;

        public override void Spawned()
        {
            mySceneHandle = gameObject.scene.handle;
            isLocalAvatar = HasInputAuthority;
            if (!isLocalAvatar) return;   // 남의 아바타는 게시하지 않는다 — 게시자는 피어당 하나

            health = GetComponent<PlayerHealthController>();
            if (health == null)
                Debug.LogError("[BGM] PlayerHealthController 없음 — 피격이 전투 판정에 들어가지 않는다", this);
            else
                health.OnDamaged += OnDamaged;

            interaction = GetComponent<IInteractionStateQuery>();
            if (interaction == null)
                Debug.LogError("[BGM] IInteractionStateQuery 없음 — 금고·공격 판정 불가", this);
            else
                lastAttackSequence = interaction.AttackSequence;   // 스폰 시점 값이 기준 (PlayerMovementController -414와 같은 패턴)
        }

        // Health 의 Render 안에서 불린다 — 여기서는 시각만 적고 게시는 하지 않는다.
        // 구독자 예외가 게시자 쪽으로 새면 그 변경 감지 루프가 통째로 끊긴다(LocalPlayerHealth 주석과 같은 이유).
        private void OnDamaged(float previous, float current) => RecordCombatEvent();

        public override void Render()
        {
            if (!isLocalAvatar) return;

            // 공격 승인 순번은 Interaction 컴포넌트의 값이라 ChangeDetector 범위 밖 — 직접 비교한다 (-414).
            // 한 프레임에 두 번 올라도 한 번으로 센다: 임계 3회는 어림이라 정확한 횟수가 필요 없고,
            // 바이트 래핑 뒤의 큰 차이를 그대로 세면 한 프레임에 전투로 튄다.
            if (interaction != null)
            {
                byte now = interaction.AttackSequence;
                if (now != lastAttackSequence)
                {
                    lastAttackSequence = now;
                    RecordCombatEvent();
                }
            }

            if (inCombat && Time.unscaledTime - lastEventTime >= CombatCalmSeconds)
                inCombat = false;

            if (!TryComputeState(out BgmState state)) return;
            if (hasPublished && lastPublished == state) return;   // 값이 바뀐 시점에만 게시한다(LocalBgm 규약)

            lastPublished = state;
            hasPublished = true;
            LocalBgm.Publish(mySceneHandle, this, state);
        }

        // 국면을 <b>먼저</b> 읽는다 — 탈출·종료에서는 국면이 금고·전투를 덮기 때문이다(아래).
        // 거짓을 돌려주면 「아직 모름」이라 게시하지 않는다 — BgmPlayer 는 틀던 곡을 그대로 둔다.
        private bool TryComputeState(out BgmState state)
        {
            state = default;

            // 국면은 스냅샷 하나로만 읽는다. CurrentMatchPhase · IsMatchPhaseReady 를 따로 부르면
            // 그 사이에 값이 바뀌어 찢어진 조합이 나온다 (MatchPhaseSnapshot 계약).
            var services = NetworkServices.Instance;
            if (services == null) return false;   // Awake 전
            MatchPhaseSnapshot snapshot = services.CurrentMatchSnapshot;

            // 시계가 없으면 국면은 「아직 모름」이다 — 백엔드가 서기 전의 Preparation 은 진짜 준비가
            // 아니라 안전한 기본값일 뿐이다(-493과 같은 가름). 여기서 가르지 않으면 로비·전환 몇 프레임 동안
            // 준비 곡이 새어 나온다. 금고·전투보다 이 가드가 앞에 있어야 한다: 국면을 모르는 채로
            // 전투 곡만 내보내면 곧 이어질 국면 곡과 순서가 뒤집힌다.
            if (!snapshot.HasClock) return false;

            if (!TryMapPhase(snapshot.Phase, out BgmState phaseState)) return false;

            // 탈출·종료에서는 금고·전투를 보지 않는다. 탈출은 마지막 1분이고 <b>그 곡의 긴박함이
            // 목적</b>인데, 거기에 전투 곡이 끼어들면 그게 깨진다 — 탈출 중에 세 대 맞는 것은 예외가
            // 아니라 기본값이라 사실상 탈출 곡이 들리지 않는다 (기획 판단 2026-09-21).
            // 대소가 아니라 같음으로 가른다 — 국면 순서의 정본은 MatchPhaseRules.NextOf 다.
            if (snapshot.Phase == MatchPhase.Escape || snapshot.Phase == MatchPhase.Ended)
            {
                state = phaseState;
                return true;
            }

            // 준비·침입에서는 금고 > 전투 > 국면 순서가 그대로다.
            if (interaction != null && interaction.IsOperatingSafe)
            {
                state = BgmState.SafeOperation;
                return true;
            }
            if (inCombat)
            {
                state = BgmState.Combat;
                return true;
            }

            state = phaseState;
            return true;
        }

        // 크기로 비교하지 않는다 — 국면 순서의 정본은 MatchPhaseRules.NextOf 이고,
        // enum 값의 대소를 읽으면 그 정본과 갈린다.
        private bool TryMapPhase(MatchPhase phase, out BgmState state)
        {
            switch (phase)
            {
                case MatchPhase.Preparation: state = BgmState.Preparation; return true;
                case MatchPhase.Intrusion: state = BgmState.Intrusion; return true;
                case MatchPhase.Escape: state = BgmState.Escape; return true;
                case MatchPhase.Ended: state = BgmState.Ended; return true;
                default:
                    // 국면이 늘었는데 여기를 안 고친 실수 — 틀던 곡을 유지한다
                    Debug.LogError($"[BGM] 모르는 국면 {phase} — 현재 곡 유지", this);
                    state = default;
                    return false;
            }
        }

        private void RecordCombatEvent()
        {
            // Time.time 이 아니라 unscaled — 일시정지로 25초 침묵 시계가 얼어붙으면
            // 메뉴를 닫는 순간까지 전투 곡이 남는다
            float now = Time.unscaledTime;

            recentEvents[recentHead] = now;
            recentHead = (recentHead + 1) % recentEvents.Length;
            if (recentCount < recentEvents.Length) recentCount++;
            lastEventTime = now;

            // 버퍼가 다 찼으면 head 가 가리키는 칸이 임계 횟수 전의 사건이다
            if (recentCount == recentEvents.Length && now - recentEvents[recentHead] <= CombatWindowSeconds)
                inCombat = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Cleanup();
            base.Despawned(runner, hasState);
        }

        private void OnDestroy() => Cleanup();

        // Despawned·OnDestroy 두 곳에서 불린다 — PlayerHealthController 와 같은 모양.
        // LocalBgm.Clear 는 소유권을 보므로 두 번 불려도, 다른 아바타가 이미 게시했어도 안전하다.
        private void Cleanup()
        {
            if (!isLocalAvatar) return;

            if (health != null)
            {
                health.OnDamaged -= OnDamaged;
                health = null;
            }
            LocalBgm.Clear(mySceneHandle, this);
        }
    }
}
