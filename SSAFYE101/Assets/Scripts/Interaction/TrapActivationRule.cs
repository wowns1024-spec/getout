using System;

namespace GetOut.Interaction
{
    // GAME_RULES 함정 운용 절의 발동 판정 — 설치 장부에서 지우고 효과를 통보하는 쪽.
    //
    // "겹쳤다"는 사건은 함정 실물의 트리거 콜라이더(맵 층)가 감지해 보고하고, 이 규칙은
    // 보고가 들어왔을 때 발동이 성립하는지만 판정한다 — 감지와 판정의 분리는 거리·시야를
    // 바깥이 재서 넣는 다른 기믹들과 같은 문법이다. 트리거 층이 도둑 캐릭터만 보고해도
    // 여기서 재검증한다("설치 완료 시점 Host 재검증"과 같은 마지막 방어선).
    //
    // 발동은 상태 전이가 아니라 소멸이다 — "발동한 함정은 소모된다". 그래서 같은 틱에
    // 두 도둑이 겹쳐도 첫 보고가 기록을 지우고, 두 번째 보고는 사라진 기록을 만나
    // 발동하지 않는다 (돈보따리 획득과 같은 선점 구조).
    //
    // 상태이상·속박 검사가 없는 이유: 발동은 배우의 상호작용(행위)이 아니라 걸리는
    // 사건이고, 원문의 상호작용 차단 목록("이동, 공격, 장비 사용, 상호작용")에
    // 함정 발동은 없다. 수면 중 밀려 들어가도 함정은 터진다.
    public sealed class TrapActivationRule
    {
        private readonly TrapPlacementLedger _placements;
        private readonly TrapCatalog _catalog;
        private readonly MoneyBagLedger _moneyBag;

        public TrapActivationRule(TrapPlacementLedger placements, TrapCatalog catalog, MoneyBagLedger moneyBag)
        {
            if (placements == null)
            {
                throw new ArgumentNullException(nameof(placements));
            }
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            _placements = placements;
            _catalog = catalog;
            _moneyBag = moneyBag;
        }

        // 트리거 겹침 보고 입구. 발동이 확정되면 그 자리에서 소모와 강제 드롭까지 끝난다.
        //
        // 작동 준비 1초의 타이머는 어댑터 몫이다 — 준비가 끝나는 시점에 어댑터가
        // TrapPlacementLedger.MarkArmed를 부르고, 그 전의 겹침은 여기서 NotArmed로 무시된다.
        //
        // <b>국면은 호출자가 안다.</b> "이 배우에게 처음인가"는 겹침을 보고하는 쪽이 들고 있는
        // 사실이고(어댑터의 체류 집합), 규칙은 그것을 받아 국면별 값을 고른다. 분기가 종류가
        // 아니라 국면에 걸리므로 종류가 늘어도 여기에 조건문이 생기지 않는다.
        public TrapActivationResult TryTrigger(int placementId, in ActorSnapshot actor,
            TrapPhase phase = TrapPhase.Trigger)
        {
            // 이미 발동해 소모됐거나 부모 오브젝트와 함께 소멸한 기록 — 동시 겹침의
            // 두 번째 보고도 여기로 떨어진다.
            if (!_placements.TryGet(placementId, out TrapPlacement placement))
            {
                return TrapActivationResult.Deny(TrapActivationDenyReason.TrapGone);
            }
            // "설치가 완료된 함정은 1초 동안 작동 준비 상태를 거친 뒤 활성화된다.
            //  준비 상태에서도 함정 외형은 보이지만 도둑에게 효과를 적용하거나
            //  발동·소모되지 않는다."
            if (placement.State != TrapPlacementState.Active)
            {
                return TrapActivationResult.Deny(TrapActivationDenyReason.NotArmed);
            }
            // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다" — 도둑의 문 잠금과 같은 맥락으로, 준비 시간(본게임 경과
            // 음수)에 밟은 함정은 발동하지 않는다(사용자 확정 2026-09-07). 소모되지도 않는다 — 본게임이 시작되면 그대로 터진다.
            // 준비 구역 물리 분리가 없는 지금(Level) 도둑이 집 안에 들어올 수 있어 이 문이 필요하다.
            if (actor.MatchElapsedSeconds < 0f)
            {
                return TrapActivationResult.Deny(TrapActivationDenyReason.PreparationLocked);
            }
            // "떨어진 일반 장비, 돈보따리, 물리 오브젝트로는 레고 함정이 발동하지 않으며
            //  도둑 캐릭터만 발동시킬 수 있다" — 집주인은 자기 함정을 밟아도 발동 없음.
            if (actor.Role != PlayerRole.Thief)
            {
                return TrapActivationResult.Deny(TrapActivationDenyReason.NotThief);
            }

            // 미등록 종류는 던진다 — 장부에 있는 함정이 카탈로그에 없다면 정의 데이터
            // 배선이 어긋난 것이고, 조용히 무시하면 밟아도 안 터지는 유령 함정이 남는다.
            TrapDefinition definition = _catalog.Get(placement.Kind);

            // 재무장 — 아직 시각이 안 됐으면 앞 국면이 열리지 않는다.
            //
            // 판단이 배우별이 아니라 <b>함정별</b>이라는 것이 핵심이다. 어떤 함정도 발동으로
            // 소모되지 않으므로, 한 도둑이 터뜨린 직후 다른 도둑이 들어오면 곧바로 다시
            // 터진다 — 호출자의 체류 집합은 배우별 사실이라 그 질문에 답하지 못한다.
            // 주먹 기계는 팔이 아직 나와 있는데 또 때린 것이 되고, 밀가루는 구름 속을
            // 따라 들어온 도둑이 명중 피해를 다시 받는다.
            //
            // 남기는 효과가 있는 종류에서는 그 효과의 수명이 곧 이 값이다. 없는 종류는
            // 뒤 국면도 없으므로 이 구간 동안 아무 일도 일어나지 않는다 —
            // 아래 TryGetEffect가 NoLingeringPhase로 거른다.
            if (definition.HasRearm && actor.MatchElapsedSeconds < placement.RearmAtSeconds)
            {
                phase = TrapPhase.Linger;
            }

            // 뒤 국면이 없는 함정에 체류 보고가 들어왔다 — 이미 걸린 배우가 그 위에 계속
            // 서 있을 뿐이므로 아무 일도 일어나지 않는다(레고·바나나).
            if (!definition.TryGetEffect(phase, out TrapEffect effect))
            {
                return TrapActivationResult.Deny(TrapActivationDenyReason.NoLingeringPhase);
            }

            // 소모와 강제 드롭은 앞 국면에만 있다. 체류 중 재적용은 값을 다시 얹을 뿐이라,
            // 여기서 소모하면 남아 있어야 할 함정이 사라지고 돈보따리를 다시 떨어뜨리면
            // 그 자리가 영구 봉쇄 구역이 된다.
            if (phase == TrapPhase.Trigger)
            {
                // 다음에 열릴 시각을 여기서 적는다. 소모되는 함정이면 아래에서 기록 자체가
                // 사라지므로 순서는 상관없다.
                if (definition.HasRearm)
                {
                    _placements.MarkRearming(placementId,
                        actor.MatchElapsedSeconds + definition.RearmSeconds);
                }
                // "발동한 함정은 소모된다" — 재사용형 함정(정의값 false)이 생기면 남는다.
                if (effect.ConsumedOnTrigger)
                {
                    _placements.Remove(placementId);
                }
                // "돈보따리를 든 도둑이 집주인이 설치한 함정에 걸리면 기절 여부와 관계없이
                //  돈보따리를 즉시 떨어뜨린다" — 운반자가 아니면 ForceDrop이 거짓을 돌려준다.
                bool dropped = effect.DropsMoneyBag
                    && _moneyBag.ForceDrop(actor.ActorId, MoneyBagDropCause.Trap);
                return TrapActivationResult.Trigger(effect, dropped);
            }

            return TrapActivationResult.Trigger(effect, false);
        }
    }
}
