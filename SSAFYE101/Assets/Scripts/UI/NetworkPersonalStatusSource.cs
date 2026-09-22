using System;
using System.Globalization;
using GetOut.Interaction;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// <see cref="ActorStatusFeed"/> 를 개인 상태 화면이 쓰는 스냅샷으로 옮긴다(B4a).
    ///
    /// <para>
    /// <b>무엇을 보일지는 <see cref="PersonalStatusMapping"/> 이 정하고, 여기는 문구를 입힌다.</b>
    /// 판단과 번역을 한 자리에 두면 규칙을 검사하려 할 때마다 문구 표가 따라붙는다.
    /// </para>
    ///
    /// <para>
    /// <b>매 틱 읽는다.</b> 피드가 알림을 주지 않는 폴링 계약이라 <see cref="Tick"/> 을 화면 쪽에서
    /// 부른다. 값이 달라졌을 때만 <see cref="Changed"/> 를 올린다 — 매 프레임 올리면 뷰가 매 프레임
    /// 다시 그린다.
    /// </para>
    /// </summary>
    public sealed class NetworkPersonalStatusSource : IPersonalStatusHudSource
    {
        private readonly int _scene;
        private readonly PersonalStatusMapping _mapping = new PersonalStatusMapping();
        private StringTable _copy;
        private PersonalStatusHudSnapshot _snapshot;

        public NetworkPersonalStatusSource(int sceneHandle) => _scene = sceneHandle;

        public PersonalStatusHudSnapshot CurrentSnapshot => _snapshot;
        public event Action Changed;

        /// <summary>문구 표를 갈아 끼운다. 언어가 바뀌면 화면 쪽이 부른다.</summary>
        public void SetCopy(StringTable copy)
        {
            _copy = copy;
            Rebuild(force: true);
        }

        public void Tick() => Rebuild(force: false);

        private void Rebuild(bool force)
        {
            PersonalStatusReading reading = _mapping.Read(ActorStatusFeed.Get(_scene));

            var next = new PersonalStatusHudSnapshot
            {
                Active = reading.Active,
                Effect = reading.Effect,
                ShowSleepEntry = reading.ShowSleepEntry,
                ShowCause = reading.ShowCause,
                // 아이콘은 상태가 정하고 원인이 덮는다 — 행동 불가 다섯 갈래를 가르는 것이 그 덮기다.
                IconName = reading.Active
                    ? PersonalStatusIcons.Resource(reading.Effect, reading.Cause)
                    : string.Empty,
                // 회차가 바뀌면 뷰가 처음부터 다시 그린다. 같은 상태가 다시 걸린 것을 알리는 유일한 통로다.
                ContextId = reading.Active ? reading.Effect + ":" + reading.Episode : string.Empty,
                Label = reading.Active ? Text(LabelKey(reading.Effect)) : string.Empty,
                // 원인이 나가는 자리는 둘이다 — 수면 진입(1.1초)과 행동 불가 지속 내내.
                // 모르는 원인은 줄을 비운다 — 지어내지 않는다.
                Cause = reading.ShowSleepEntry || reading.ShowCause
                    ? Text(CauseKey(reading.Cause))
                    : string.Empty,
                RemainingText = reading.HasTimer ? Seconds(reading.RemainingSeconds) : string.Empty,
                // 모션 저감은 제품에 공급이 없다. 있는 척하지 않는다 — 설정 항목이 서면 그때 잇는다(D6).
                ReduceMotion = false,
            };

            if (!force && Same(next, _snapshot)) { return; }
            _snapshot = next;
            Changed?.Invoke();
        }

        private static bool Same(in PersonalStatusHudSnapshot a, in PersonalStatusHudSnapshot b)
            => a.Active == b.Active && a.Effect == b.Effect && a.ShowSleepEntry == b.ShowSleepEntry
               && a.ShowCause == b.ShowCause && a.IconName == b.IconName
               && a.ContextId == b.ContextId && a.Label == b.Label && a.Cause == b.Cause
               && a.RemainingText == b.RemainingText && a.ReduceMotion == b.ReduceMotion;

        private static string LabelKey(PersonalStatusEffect effect)
        {
            switch (effect)
            {
                case PersonalStatusEffect.Sleep: return PersonalStatusTextKeys.Sleep;
                case PersonalStatusEffect.Taser: return PersonalStatusTextKeys.Taser;
                case PersonalStatusEffect.Knockdown: return PersonalStatusTextKeys.Knockdown;
                case PersonalStatusEffect.Bound: return PersonalStatusTextKeys.Bound;
                default: return null;
            }
        }

        private static string CauseKey(IncapacitationCause cause)
        {
            switch (cause)
            {
                case IncapacitationCause.TranquilizerGun: return PersonalStatusTextKeys.CauseTranquilizer;
                case IncapacitationCause.TaserGun: return PersonalStatusTextKeys.CauseTaser;
                case IncapacitationCause.CableTie: return PersonalStatusTextKeys.CauseCableTie;
                case IncapacitationCause.TrapLego: return PersonalStatusTextKeys.CauseTrapLego;
                case IncapacitationCause.TrapPunch: return PersonalStatusTextKeys.CauseTrapPunch;
                case IncapacitationCause.TrapFlour: return PersonalStatusTextKeys.CauseTrapFlour;
                case IncapacitationCause.TrapBounce: return PersonalStatusTextKeys.CauseTrapBounce;
                // 칸을 내지 않은 함정 — 「함정 작동」으로 뭉뚱그린다(TrapCauseMapping 의 default).
                case IncapacitationCause.Trap: return PersonalStatusTextKeys.CauseTrap;
                // Unknown 은 체력 소진 기절이다. 승인 시안도 그 화면에 원인 줄이 없다.
                default: return null;
            }
        }

        /// <summary>소수 첫째 자리까지. 올림이 아니라 버림이면 0.0 초가 오래 남는다.</summary>
        private string Seconds(float remaining)
        {
            float clamped = remaining < 0f ? 0f : remaining;
            return string.Format(Text(PersonalStatusTextKeys.Seconds),
                clamped.ToString("0.0", CultureInfo.InvariantCulture));
        }

        /// <summary>표가 아직 없거나 키가 비면 빈 문자열이다. <b>키 이름을 화면에 내지 않는다.</b></summary>
        private string Text(string key)
        {
            if (string.IsNullOrEmpty(key) || _copy == null) { return string.Empty; }
            var entry = _copy.GetEntry(key);
            return entry == null ? string.Empty : entry.GetLocalizedString();
        }
    }
}
