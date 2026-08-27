using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 돈보따리 장부 — 하나뿐인 목표물이 지금 어디에 있고 누구 것인가.
    //
    // 속박 장부(RestraintLedger)·좌석(CarSeats)과 같은 자리의 물건이지만 무게가 다르다.
    // 승패가 이 장부의 마지막 상태에 직접 걸려 있기 때문이다 — "돈보따리가 반출되지
    // 않았고 남은 도둑 전원이 속박되어 구조 가능한 자유 도둑이 없다면 집주인 승리로
    // 즉시 종료한다" / "이미 돈보따리가 반출되었다면 집주인의 패배는 유지한다".
    //
    // 획득·내려놓기는 홀드가 아니라 즉시형이고, 동시 요청의 중재는 이 장부가 한다 —
    // "여러 캐릭터가 동시에 요청하면 Host가 먼저 승인한 한 명에게만 소유권을 이전한다".
    // 먼저 승인한 한 명이란 Host가 요청을 처리하는 순서상 첫 번째이고, 두 번째 요청은
    // 그때 이미 Carried 상태를 만나 거부된다.
    //
    // 이동속도 10% 감소, 반짝임 표시, 바닥 위치의 유효성 실측, 안전 하차 지점 좌표는
    // 각각 Player·UI·Level 층의 일이라 여기 없다. 이 장부는 소유권과 반출만 안다.
    public sealed class MoneyBagLedger
    {
        private readonly RestraintLedger _restraints;
        private readonly MoneyBagSettings _settings;

        private MoneyBagLocation _location = MoneyBagLocation.InSafe;
        private int _carrierId;              // 0 = 아무도 들고 있지 않음
        private int _voluntaryDropperId;     // 자발적으로 내려놓은 사람 (그 사람만 막힌다)
        private float _repickupBlockedUntil; // 본게임 경과 시간 기준

        public MoneyBagLocation Location => _location;

        // 운반자의 ActorId. 아무도 들고 있지 않으면 0.
        public int CarrierId => _location == MoneyBagLocation.Carried ? _carrierId : 0;

        // 종료 판정이 읽는 단 하나의 사실.
        public bool IsExtracted => _location == MoneyBagLocation.Extracted;

        public MoneyBagLedger(RestraintLedger restraints, MoneyBagSettings settings)
        {
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _restraints = restraints;
            _settings = settings;
        }

        // 금고 개방 시 호출한다 — "금고가 열리기 전에는 돈보따리를 획득할 수 없다".
        // 되돌아가는 길은 없다: "집주인은 ... 금고에 다시 넣을 수는 없다". 이미 나왔으면 무시(멱등).
        public bool ReleaseFromSafe()
        {
            if (_location != MoneyBagLocation.InSafe)
            {
                return false;
            }
            _location = MoneyBagLocation.OnGround;
            return true;
        }

        // 즉시형 획득. 승인되면 그 자리에서 소유권이 넘어간다.
        public MoneyBagPickupResult TryPickUp(in ActorSnapshot actor)
        {
            switch (_location)
            {
                case MoneyBagLocation.InSafe:
                    return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.StillInSafe);
                case MoneyBagLocation.Extracted:
                    return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.AlreadyExtracted);
                case MoneyBagLocation.Carried:
                    // "다른 캐릭터가 들고 있는 돈보따리를 직접 빼앗을 수 없다" —
                    // 이미 들고 있는 본인의 중복 요청도 같은 사유로 막는다.
                    return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.AlreadyCarried);
            }

            // 수면·테이저 행동 불가·기절은 모두 "상호작용을 막는다"가 원문이다.
            if (actor.IsIncapacitated)
            {
                return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.ActorIncapacitated);
            }
            // "속박된 도둑은 이동, 공격, 장비 사용, 상호작용을 할 수 없다" —
            // 묶인 자리에 돈보따리가 떨어져도 주울 수 없다.
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.ActorRestrained);
            }
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.TooFar);
            }
            // "자발적으로 내려놓은 캐릭터는 정확히 0.5초 동안 다시 획득할 수 없다" —
            // 정확히 0.5초가 지난 시점은 허용한다(금지는 그 앞까지). 다른 캐릭터는
            // 이 검사에 걸리지 않는다: "다른 유효 캐릭터의 즉시 획득은 막지 않는다".
            if (actor.ActorId == _voluntaryDropperId && actor.MatchElapsedSeconds < _repickupBlockedUntil)
            {
                return MoneyBagPickupResult.Deny(MoneyBagPickupDenyReason.RepickupBlocked);
            }

            _location = MoneyBagLocation.Carried;
            _carrierId = actor.ActorId;
            ClearRepickupBlock();
            return MoneyBagPickupResult.Allow();
        }

        // 즉시형 내려놓기. 도둑·집주인 모두 할 수 있다.
        //
        // hasValidGroundSpot은 바깥(맵 층)이 잰 사실이다 — "Host가 유효한 바닥 위치를
        // 확인한 뒤 돈보따리를 즉시 내려놓는다. 유효한 위치를 확보할 수 없으면 요청을
        // 거부하고 운반 상태를 유지한다". 어떤 표면이 유효한지는 규칙이 아니라 맵이 안다.
        public MoneyBagDropResult TryDropVoluntarily(in ActorSnapshot actor, bool hasValidGroundSpot)
        {
            if (_location != MoneyBagLocation.Carried || _carrierId != actor.ActorId)
            {
                return MoneyBagDropResult.Deny(MoneyBagDropDenyReason.NotCarrier);
            }
            if (!hasValidGroundSpot)
            {
                return MoneyBagDropResult.Deny(MoneyBagDropDenyReason.NoValidGround);
            }

            PutOnGround();
            _voluntaryDropperId = actor.ActorId;
            _repickupBlockedUntil = actor.MatchElapsedSeconds + _settings.RepickupBlockSeconds;
            return MoneyBagDropResult.Allow();
        }

        // 기절·수면·테이저·함정·연결 해제로 손에서 떨어질 때 호출한다.
        // 자발적 드롭과 달리 재획득 금지가 걸리지 않는다 — 원문이 그 금지를 자발에만 건다.
        // (감지 자체는 Player·전투 층의 일이고, 여기는 사건이 들어왔을 때의 처리만 연다.)
        public bool ForceDrop(int actorId, MoneyBagDropCause cause)
        {
            if (cause == MoneyBagDropCause.Voluntary)
            {
                throw new ArgumentException("자발적 내려놓기는 TryDropVoluntarily로 처리한다 — 재획득 금지가 달라진다.", nameof(cause));
            }
            if (_location != MoneyBagLocation.Carried || _carrierId != actorId)
            {
                return false;
            }
            PutOnGround();
            ClearRepickupBlock();
            return true;
        }

        // 탈출이 확정된 배우 한 명에 대해 호출한다. 그가 들고 있었다면 반출이다.
        //
        // 자동차와 하수구가 같은 한 문장으로 수렴한다 — 자동차는 "운전자가 아닌 탑승자가
        // 돈보따리를 들고 있어도 자동차에 돈보따리가 실린 것으로 판정한다"라 탑승자
        // 각각에 대해 부르면 되고, 하수구는 나가는 도둑 본인에 대해 부르면 된다.
        // 한 번 반출되면 되돌아가지 않는다 — 승패의 근거이기 때문이다.
        public bool TryExtractCarriedBy(int escapedActorId)
        {
            if (_location != MoneyBagLocation.Carried || _carrierId != escapedActorId)
            {
                return false;
            }
            _location = MoneyBagLocation.Extracted;
            _carrierId = 0;
            ClearRepickupBlock();
            return true;
        }

        // 자동차 출발처럼 여러 명이 한꺼번에 빠져나가는 경로용. CarDepartureRule의
        // TryMarkDeparted가 돌려주는 탑승자 목록을 그대로 넘기면 된다 — 어댑터가 직접
        // 돌면서 한 명을 빠뜨리는 실수를 막는다.
        public bool TryExtractCarriedByAny(IReadOnlyList<int> escapedActorIds)
        {
            if (escapedActorIds == null)
            {
                throw new ArgumentNullException(nameof(escapedActorIds));
            }
            for (int i = 0; i < escapedActorIds.Count; i++)
            {
                if (TryExtractCarriedBy(escapedActorIds[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private void PutOnGround()
        {
            _location = MoneyBagLocation.OnGround;
            _carrierId = 0;
        }

        private void ClearRepickupBlock()
        {
            _voluntaryDropperId = 0;
            _repickupBlockedUntil = 0f;
        }
    }
}
