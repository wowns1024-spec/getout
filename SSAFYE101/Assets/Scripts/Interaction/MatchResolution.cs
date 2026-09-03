using System;
using System.Collections.Generic;
using GetOut.Core;

namespace GetOut.Interaction
{
    // 경기 종료 판정 — 지금까지의 기믹들이 마지막으로 수렴하는 곳.
    //
    // "승패 계산은 Host의 단일 판정 로직에서 수행하며 UI가 자체적으로 결과를 추론하지
    // 않는다" — 그래서 개인 결과의 확정은 이 한 곳만 지난다. 하수구·자동차 규칙은
    // "완료됐다"까지만 알고, 그 완료가 무엇을 뜻하는지는 여기서 정해진다.
    //
    // 이 클래스의 핵심은 순서다. 마지막 탈출로를 도둑 한 명이 사용 완료하는 순간
    // "자동차와 하수구가 모두 사용되면 맵에 남은 모든 도둑을 즉시 체포됨으로 처리하고
    // 경기를 종료한다"가 같은 틱에 발동한다. 순서를 정하지 않으면 방금 탈출한 도둑까지
    // "맵에 남은 도둑"으로 쓸려 체포된다. 그래서 탈출 처리는 언제나
    //   ① 탈출자의 개인 결과 확정(= 맵에서 빠짐) → ② 탈출로 소진 마킹 → ③ 종료 판정
    // 순으로 한 호출 안에서 원자적으로 끝난다. 아래 Resolve* 메서드가 그 순서 자체다.
    //
    // 사실은 전부 바깥 장부에서 읽는다 — 반출 여부는 돈보따리 장부, 자유 도둑 여부는
    // 속박 장부. 여기가 따로 보관하는 것은 개인 결과와 탈출로 소진뿐이다.
    // 누적 재화 정산(균등 분배·전원 탈출 보너스·집주인 저지 보상)과 결과 화면은
    // 이 판정 위에 얹히는 별도 층이라 여기 없다.
    public sealed class MatchResolution
    {
        private readonly MoneyBagLedger _moneyBag;
        private readonly RestraintLedger _restraints;
        private readonly int[] _thieves;                        // 순회 순서를 고정한다 (Host 판정 재현성)
        private readonly Dictionary<int, PersonalOutcome> _outcomes;

        private bool _carSpent;
        private bool _sewerSpent;
        private MatchEndReason _endReason;

        // 도둑 명부는 경기 시작 시점에 정해지고 바뀌지 않는다 — "정확히 5인 시작,
        // 비공개 방 코드/친구 초대만, 중도 참가 불허". 집주인은 개인 결과를 갖지 않으므로
        // 명부에 넣지 않는다 (집주인의 승패는 HomeownerWins 하나로 답한다).
        public MatchResolution(IReadOnlyList<int> thiefActorIds, MoneyBagLedger moneyBag, RestraintLedger restraints)
        {
            if (thiefActorIds == null)
            {
                throw new ArgumentNullException(nameof(thiefActorIds));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            if (thiefActorIds.Count == 0)
            {
                throw new ArgumentException("도둑 없이 경기 종료를 판정할 수 없다.", nameof(thiefActorIds));
            }

            _thieves = new int[thiefActorIds.Count];
            _outcomes = new Dictionary<int, PersonalOutcome>(thiefActorIds.Count);
            for (int i = 0; i < thiefActorIds.Count; i++)
            {
                int actorId = thiefActorIds[i];
                if (_outcomes.ContainsKey(actorId))
                {
                    throw new ArgumentException("도둑 명부에 같은 배우가 두 번 들어 있다.", nameof(thiefActorIds));
                }
                _thieves[i] = actorId;
                _outcomes[actorId] = PersonalOutcome.Undetermined;
            }

            _moneyBag = moneyBag;
            _restraints = restraints;
        }

        public IReadOnlyList<int> Thieves => _thieves;

        public MatchEndReason EndReason => _endReason;

        public bool IsEnded => _endReason != MatchEndReason.None;

        // 집주인의 승패. "경기 종료 시 자동차와 하수구 모두 돈보따리 반출에 실패했다면
        // 집주인은 승리한다" — 어느 이유로 끝났는지와 무관하게 반출 여부 하나로 갈린다.
        // 종료 전에는 아직 확정되지 않았다는 뜻으로 false다.
        public bool HomeownerWins => IsEnded && !_moneyBag.IsExtracted;

        // 아직 개인 결과가 확정되지 않은 도둑 수 = 맵에 남은 도둑 수.
        public int RemainingThiefCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _thieves.Length; i++)
                {
                    if (_outcomes[_thieves[i]] == PersonalOutcome.Undetermined)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public PersonalOutcome GetOutcome(int actorId)
        {
            if (!_outcomes.TryGetValue(actorId, out PersonalOutcome outcome))
            {
                throw new ArgumentException("도둑 명부에 없는 배우의 개인 결과를 물었다.", nameof(actorId));
            }
            return outcome;
        }

        public bool IsRouteSpent(EscapeRoute route)
        {
            switch (route)
            {
                case EscapeRoute.Car:
                    return _carSpent;
                case EscapeRoute.Sewer:
                    return _sewerSpent;
                default:
                    // 탈출로를 늘렸는데 소진 판정을 갱신하지 않으면 "모두 사용됨"이 조용히
                    // 빨리 참이 된다. 빠뜨리면 시끄럽게 실패시킨다.
                    throw new ArgumentOutOfRangeException(nameof(route), "소진 판정이 모르는 탈출로다.");
            }
        }

        // 하수구 탈출 완료 시 호출한다. 하수구 규칙의 MarkUsed와 짝이다.
        // "돈보따리를 가지고 하수구로 탈출한 도둑은 개인 승리한다."
        //
        // 이미 결과가 확정된 도둑의 완료 통보는 확정 없이 돌려보낸다(Settled = false).
        // 홀드 도중 연결이 끊긴 도둑이 이탈로 확정된 뒤 그 홀드가 완료되는 경로가 있기
        // 때문이다. 이 경우 하수구는 소진되지 않는다 — "예약자의 상호작용이 취소되면
        // 하수구를 소모하지 않고 다른 도둑이 즉시 예약할 수 있다".
        // 그래서 규칙 쪽 MarkUsed도 이 호출이 Settled로 답한 뒤에 하는 것이 안전하다.
        public EscapeResolution ResolveSewerEscape(int escapedActorId)
        {
            RequireRunning();
            RequireRouteUnspent(EscapeRoute.Sewer);
            if (GetOutcome(escapedActorId) != PersonalOutcome.Undetermined)
            {
                return new EscapeResolution(PersonalOutcome.Undetermined, false, MatchEndReason.None);
            }

            // ① 개인 결과 먼저 — 반출 판정도 이 단계에 속한다.
            bool extracted = _moneyBag.TryExtractCarriedBy(escapedActorId);
            PersonalOutcome outcome = extracted ? PersonalOutcome.Victory : PersonalOutcome.Escaped;
            Settle(escapedActorId, outcome);

            // ② 그다음에 경로 소진 → ③ 종료 판정
            _sewerSpent = true;
            return new EscapeResolution(outcome, extracted, CheckEnd());
        }

        // 자동차 출발 확정 시 호출한다. 목록은 CarDepartureRule.TryMarkDeparted가 돌려준
        // 출발 순간의 탑승자 그대로다 — "출발 순간 탑승 중인 도둑만 자동차 탈출 결과에
        // 포함한다". 운반자 한 명이 아니라 그 차의 탑승자 전원이 같은 결과를 받는다.
        //
        // 돌려주는 Outcome은 이 출발로 확정된 값 하나뿐이라 건너뛴 탑승자(이미 결과가
        // 있던 도둑)까지 대표한다. 개인별 정본은 언제나 GetOutcome(actorId)이므로
        // 결과 화면·통계는 이 값이 아니라 그쪽을 읽어야 한다.
        public EscapeResolution ResolveCarDeparture(IReadOnlyList<int> departedOccupants)
        {
            RequireRunning();
            RequireRouteUnspent(EscapeRoute.Car);
            if (departedOccupants == null)
            {
                throw new ArgumentNullException(nameof(departedOccupants));
            }
            // 출발시킨 조수석 탑승자가 반드시 있으므로 빈 목록은 호출 측의 오류다.
            if (departedOccupants.Count == 0)
            {
                throw new ArgumentException("탑승자 없는 자동차 출발은 성립하지 않는다.", nameof(departedOccupants));
            }

            // 확정을 시작하기 전에 명부 소속만 검사한다 — 중간에 던지면 절반만 확정된 채
            // 남은 도둑 집합이 어긋난다. 이미 결과가 확정된 탑승자는 여기서 걸러내지
            // 않는다. 그건 오류가 아니라 건너뛸 대상이다(아래 참조).
            for (int i = 0; i < departedOccupants.Count; i++)
            {
                if (!_outcomes.ContainsKey(departedOccupants[i]))
                {
                    throw new ArgumentException("도둑 명부에 없는 배우가 탑승자 목록에 있다.", nameof(departedOccupants));
                }
            }

            // ① "운전자가 아닌 탑승자가 돈보따리를 들고 있어도 자동차에 돈보따리가 실린
            //    것으로 판정한다" — 목록 전체에 대해 한 번 묻는다.
            bool extracted = _moneyBag.TryExtractCarriedByAny(departedOccupants);
            PersonalOutcome outcome = extracted ? PersonalOutcome.Victory : PersonalOutcome.Escaped;
            for (int i = 0; i < departedOccupants.Count; i++)
            {
                int actorId = departedOccupants[i];
                // 이미 결과가 확정된 탑승자는 건너뛴다 — 이탈한 도둑이 좌석에 남아 있을 수
                // 있기 때문이다(좌석 정리는 좌석 장부의 몫이라 여기가 보장하지 못한다).
                // 출발은 되돌릴 수 없으므로 여기서 던지면 정말로 탈출한 나머지 탑승자가
                // 미확정으로 남아 경찰 도착 때 체포된다. 같은 배우가 두 번 들어 있어도
                // 두 번째는 이 검사에 걸려 결과가 뒤집히지 않는다.
                if (_outcomes[actorId] != PersonalOutcome.Undetermined)
                {
                    continue;
                }
                Settle(actorId, outcome);
            }

            // ② 경로 소진 → ③ 종료 판정
            _carSpent = true;
            return new EscapeResolution(outcome, extracted, CheckEnd());
        }

        // 6분 경찰 도착 시 호출한다. "6분 경찰 도착 시각에 완료되지 않은 자동차 출발과
        // 하수구 탈출 상호작용은 즉시 취소한다. 이후 맵에 남은 도둑을 체포됨으로 처리하고
        // 경기를 종료한다" — 미완료 홀드의 취소는 홀드 층이 이미 한다(탈출 시간 창이
        // 마감을 넘긴 홀드를 거부한다). 여기는 그 "이후"만 한다.
        //
        // 같은 시각에 완료된 탈출은 성공이므로("완료 시각이 6분 경찰 도착 시각과 같거나
        // 빠를 때만 성공"), 같은 틱이라면 탈출 처리가 이 호출보다 먼저여야 한다.
        public MatchEndReason ResolvePoliceArrival()
        {
            if (IsEnded)
            {
                return _endReason;
            }
            ArrestRemaining();
            return End(MatchEndReason.PoliceArrived);
        }

        // 연결 해제된 배우의 처리. 이탈도 경기를 끝낼 수 있으므로(마지막 미확정 도둑이
        // 빠지면 전원 결과 확정) 다른 판정과 같은 모양으로 종료 이유를 돌려준다.
        // 이미 결과가 있거나 경기가 끝났으면 결과를 바꾸지 않는다 — 확정은 뒤집히지 않는다.
        // 좌석 해제 같은 다른 장부 정리는 각 장부의 몫이라 여기서 하지 않는다.
        public MatchEndReason ResolveDisconnect(int actorId)
        {
            if (IsEnded)
            {
                return _endReason;
            }
            // "연결 해제되면 마지막 유효 위치에 즉시 떨어뜨린다" — 들고 사라지면 반출도
            // 회수도 불가능한 돈보따리가 된다. 집주인도 "떨어진 돈보따리를 들어 다른
            // 위치로 옮길 수 있"으므로 도둑 명부 검사보다 이 처리가 먼저다.
            // 들고 있지 않았으면 무시된다(멱등).
            _moneyBag.ForceDrop(actorId, MoneyBagDropCause.Disconnected);

            // 집주인은 개인 결과를 갖지 않는다 — 돈보따리만 내려놓고 끝난다.
            if (!_outcomes.TryGetValue(actorId, out PersonalOutcome outcome))
            {
                return _endReason;
            }
            if (outcome != PersonalOutcome.Undetermined)
            {
                return _endReason;
            }
            Settle(actorId, PersonalOutcome.Disconnected);
            return CheckEnd();
        }

        // 이 클래스 밖에서 사실이 바뀐 뒤 다시 판정한다 — 속박이 적용·해제된 직후가
        // 그 자리다. 조기 종료 조건이 속박 장부를 읽기 때문이다.
        public MatchEndReason EvaluateEnd() => CheckEnd();

        private MatchEndReason CheckEnd()
        {
            if (IsEnded)
            {
                return _endReason;
            }

            // "탈출 경로가 남아 있더라도 모든 도둑의 탈출·체포 결과가 이미 확정되면
            //  남은 시간을 기다리지 않고 경기를 종료한다."
            // 아래 두 조건보다 먼저 본다 — 체포될 도둑이 하나도 없는데 자동 체포로
            // 끝났다고 보고하면 결과 화면이 잡히지 않은 도둑을 잡혔다고 말하게 된다.
            if (RemainingThiefCount == 0)
            {
                return End(MatchEndReason.AllOutcomesSettled);
            }

            // "자동차와 하수구가 모두 사용되면 맵에 남은 모든 도둑을 즉시 체포됨으로
            //  처리하고 경기를 종료한다." 이 시점의 "맵에 남은 도둑"에는 방금 탈출한
            //  도둑이 없다 — 개인 결과가 먼저 확정됐기 때문이다.
            if (_carSpent && _sewerSpent)
            {
                ArrestRemaining();
                return End(MatchEndReason.EscapeRoutesExhausted);
            }

            // "돈보따리가 반출되지 않았고 남은 도둑 전원이 속박되어 구조 가능한 자유
            //  도둑이 없다면 집주인 승리로 즉시 종료한다" / "이미 돈보따리가 반출되었다면
            //  집주인의 패배는 유지하고 속박된 도둑의 개인 결과만 체포됨으로 처리한다."
            // 두 문장은 체포 처리에서 같고 집주인의 승패에서만 갈리므로, 판정은 하나로 두고
            // 승패는 반출 여부(HomeownerWins)가 답한다.
            if (AllRemainingRestrained())
            {
                ArrestRemaining();
                return End(MatchEndReason.AllThievesRestrained);
            }

            return MatchEndReason.None;
        }

        // 남은 도둑이 하나도 없으면 이 조건은 성립하지 않는다 — 그건 전원 결과 확정이지
        // 전원 속박이 아니다. 속박되지 않은 남은 도둑이 한 명이라도 있으면 그가 구조
        // 가능한 자유 도둑이다 ("자유로운 다른 도둑이 가위 아이템을 사용해 케이블타이를
        // 자를 때만 조기에 구조할 수 있다"). 수면·기절은 스스로 풀리므로 자유 도둑이다.
        private bool AllRemainingRestrained()
        {
            bool hasRemaining = false;
            for (int i = 0; i < _thieves.Length; i++)
            {
                int actorId = _thieves[i];
                if (_outcomes[actorId] != PersonalOutcome.Undetermined)
                {
                    continue;
                }
                hasRemaining = true;
                if (!_restraints.IsRestrained(actorId))
                {
                    return false;
                }
            }
            return hasRemaining;
        }

        private void ArrestRemaining()
        {
            for (int i = 0; i < _thieves.Length; i++)
            {
                int actorId = _thieves[i];
                if (_outcomes[actorId] == PersonalOutcome.Undetermined)
                {
                    _outcomes[actorId] = PersonalOutcome.Arrested;
                }
            }
        }

        private void Settle(int actorId, PersonalOutcome outcome)
        {
            _outcomes[actorId] = outcome;
        }

        private MatchEndReason End(MatchEndReason reason)
        {
            _endReason = reason;
            // "종료 시 속박 여부는 변환 직전 상태를 보존한다" — 모든 종료 경로가 지나는 이 한 곳에서
            // 찍는다. 체포 변환(ArrestRemaining)은 개인 결과만 바꾸고 속박 장부는 건드리지 않으므로
            // 앞뒤 순서는 값에 영향이 없고, 종료 뒤의 구조 완료에 흔들리지 않게 고정하는 것이 목적이다.
            _restraints.CaptureEndStatistics();
            return reason;
        }

        private void RequireRunning()
        {
            // 끝난 판에 탈출이 들어오는 것은 순서 계약이 깨졌다는 뜻이다 — 같은 틱이라면
            // 탈출을 먼저 처리해야 한다. 조용히 무시하면 탈출한 도둑이 체포로 남는다.
            if (IsEnded)
            {
                throw new InvalidOperationException("이미 종료된 경기에서 탈출을 확정할 수 없다 — 같은 틱이면 탈출 처리가 먼저다.");
            }
        }

        // "하수구는 한 판에 한 번, 도둑 한 명만 사용할 수 있다" / "자동차는 한 판에 한 번만
        // 출발할 수 있고" — 각 규칙 객체가 이미 막지만, 소진 여부의 최종 근거는 여기다.
        // 규칙 객체를 다시 만들거나 완료 통보가 두 번 들어오면 규칙 쪽 표시는 되살아나도
        // 이 장부는 되살아나지 않는다.
        private void RequireRouteUnspent(EscapeRoute route)
        {
            if (IsRouteSpent(route))
            {
                throw new InvalidOperationException("이미 사용된 탈출로다 — 한 판에 한 번뿐이다.");
            }
        }

    }
}
