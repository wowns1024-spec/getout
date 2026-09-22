using GetOut.Core;
using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>공급값 한 벌을 화면이 쓰는 모양으로 옮긴 것. 문구는 아직 붙지 않았다.</summary>
    public readonly struct PersonalStatusReading
    {
        /// <summary>알약을 띄우는가. <c>Normal</c> 은 띄우지 않는다.</summary>
        public readonly bool Active;

        public readonly PersonalStatusEffect Effect;

        /// <summary>수면 진입 화면인가. <b>지속 시간은 뷰가 센다</b>(1.1초).</summary>
        public readonly bool ShowSleepEntry;

        /// <summary>
        /// 원인 줄을 <b>걸려 있는 동안 내내</b> 그리는가. 수면 진입(1.1초짜리)과는 다른 축이다.
        /// </summary>
        public readonly bool ShowCause;

        /// <summary>남은 시간을 그리는가. 무한 지속과 속박은 그리지 않는다.</summary>
        public readonly bool HasTimer;

        public readonly float RemainingSeconds;

        /// <summary>원인. <see cref="ShowSleepEntry"/> 나 <see cref="ShowCause"/> 가 참일 때 화면에 나간다.</summary>
        public readonly IncapacitationCause Cause;

        /// <summary>몇 번째 상태인가. 같은 상태가 다시 걸린 것을 뷰에 알리는 재료다.</summary>
        public readonly int Episode;

        public PersonalStatusReading(bool active, PersonalStatusEffect effect, bool showSleepEntry,
            bool showCause, bool hasTimer, float remainingSeconds, IncapacitationCause cause, int episode)
        {
            Active = active;
            Effect = effect;
            ShowSleepEntry = showSleepEntry;
            ShowCause = showCause;
            HasTimer = hasTimer;
            RemainingSeconds = remainingSeconds;
            Cause = cause;
            Episode = episode;
        }
    }

    /// <summary>
    /// <see cref="ActorStatusState"/> 를 개인 상태 표시로 옮긴다. <b>B4a 의 판단이 전부 여기 있다.</b>
    ///
    /// <para>
    /// <b>상태를 든다.</b> 공급값에는 「새로 걸린 것인가」가 없어서 — 남은 시간만 온다 —
    /// 직전 값과 견줘야 재적용을 알 수 있다. 그래서 순수 함수가 아니라 개체다.
    /// </para>
    /// </summary>
    public sealed class PersonalStatusMapping
    {
        /// <summary>남은 시간이 이만큼 늘면 다시 걸린 것으로 본다. 틱 사이 오차로 흔들리지 않을 만큼이다.</summary>
        private const float RefreshedBy = .25f;

        private PersonalStatusEffect _effect = PersonalStatusEffect.Normal;
        private float _remaining;
        private bool _hadRemaining;
        private int _episode;

        public PersonalStatusReading Read(in ActorStatusState state)
        {
            PersonalStatusEffect effect = EffectOf(state);
            bool active = state.IsReady && effect != PersonalStatusEffect.Normal;

            // 시간으로 풀리지 않는 것은 시간을 그리지 않는다.
            // 속박은 동료가 와야 풀리고, 무한 지속은 끝이 정해지지 않았다 —
            // 0.0초는 곧 풀린다는 거짓말이고 ∞ 는 승인 시안에 없는 기호다.
            bool hasTimer = active
                && effect != PersonalStatusEffect.Bound
                && state.HasRemaining
                && !float.IsInfinity(state.RemainingSeconds);

            bool started = active && (effect != _effect || Refreshed(state, hasTimer));
            if (started) { _episode++; }

            // <b>행동 불가만 원인을 계속 말한다.</b> 그 화면으로 오는 길이 다섯이라(테이저·레고·주먹·
            // 밀가루·바운스 천장) 이름과 시간만으로는 무엇에 당했는지 알 수 없다 — 0.3초짜리 레고와
            // 3초짜리 테이저가 같은 「행동 불가」로 뜬다.
            //
            // 나머지 셋은 그대로 둔다. 수면은 거는 것이 마취총뿐이라 진입 화면이 이미 다 말했고,
            // 기절·포박은 승인 시안에 원인 줄이 없다(사용자 결정 2026-09-21).
            bool showCause = active
                && effect == PersonalStatusEffect.Taser
                && state.Cause != IncapacitationCause.Unknown;

            _effect = active ? effect : PersonalStatusEffect.Normal;
            _remaining = hasTimer ? state.RemainingSeconds : 0f;
            _hadRemaining = hasTimer;

            return new PersonalStatusReading(
                active,
                active ? effect : PersonalStatusEffect.Normal,
                // 수면은 걸린 순간에만 원인을 말한다. 그 뒤로는 남은 시간을 말한다.
                started && effect == PersonalStatusEffect.Sleep,
                showCause,
                hasTimer,
                hasTimer ? state.RemainingSeconds : 0f,
                state.Cause,
                _episode);
        }

        /// <summary>
        /// 같은 상태가 <b>다시</b> 걸렸는가. 공급값에 표시가 없어 <b>남은 시간이 늘어난 것</b>이 유일한 단서다.
        /// </summary>
        private bool Refreshed(in ActorStatusState state, bool hasTimer)
            => hasTimer && _hadRemaining && state.RemainingSeconds > _remaining + RefreshedBy;

        /// <summary>
        /// 어느 상태를 보일지. <b>알약은 한 번에 하나다.</b>
        ///
        /// <para>
        /// <b>행동 불가가 속박보다 먼저다</b>(기절 &gt; 수면 &gt; 테이저). 묶인 채로 기절할 수 있는데,
        /// 행동 불가는 시간이 지나면 스스로 풀리고 <b>속박은 동료가 와야 풀린다.</b>
        /// 그래서 속박이 「바닥」으로 남는다 — 위엣것이 풀리면 속박이 드러난다.
        /// </para>
        /// </summary>
        private static PersonalStatusEffect EffectOf(in ActorStatusState state)
        {
            switch (state.Kind)
            {
                case IncapacitationKind.KnockedOut: return PersonalStatusEffect.Knockdown;
                case IncapacitationKind.Asleep: return PersonalStatusEffect.Sleep;
                case IncapacitationKind.Disabled: return PersonalStatusEffect.Taser;
            }

            return state.IsRestrained ? PersonalStatusEffect.Bound : PersonalStatusEffect.Normal;
        }
    }
}
