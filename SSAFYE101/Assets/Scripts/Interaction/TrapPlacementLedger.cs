using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 설치 장부 — 지금 맵에 무엇이 깔려 있는가.
    //
    // 속박 장부(RestraintLedger)·좌석(CarSeats)과 같은 자리의 물건이다. 설치 규칙(쓰기),
    // 회수 규칙(읽고 지우기), 후속 발동 판정(읽고 지우기)이 같은 사실을 공유하므로
    // 상태를 규칙에서 분리했다.
    //
    // "맵 동시 설치 한도는 6개로 시작한다" — 한도는 장부가 지킨다. 준비 상태의 함정도
    // 자리를 차지한다(설치된 것이므로).
    public sealed class TrapPlacementLedger
    {
        private readonly Dictionary<int, TrapPlacement> _placements = new Dictionary<int, TrapPlacement>();
        private readonly int _maxActivePlacements;
        private int _nextPlacementId = 1; // 0은 "없음"을 뜻하므로 쓰지 않는다

        public TrapPlacementLedger(int maxActivePlacements)
        {
            if (maxActivePlacements <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxActivePlacements), "설치 한도는 1개 이상이어야 한다.");
            }
            _maxActivePlacements = maxActivePlacements;
        }

        public int Count => _placements.Count;

        public bool IsFull => _placements.Count >= _maxActivePlacements;

        // 설치 완료가 확정된 순간에만 부른다. 한도를 넘기면 0을 돌려준다 —
        // 규칙이 먼저 거부하므로 정상 경로에서는 일어나지 않지만, 장부가 마지막 방어선이다.
        public int Place(int ownerId, TrapKind kind, int parentObjectId)
        {
            if (kind == TrapKind.None)
            {
                throw new ArgumentException("함정 종류가 지정되지 않았다.", nameof(kind));
            }
            if (IsFull)
            {
                return 0;
            }
            int placementId = _nextPlacementId++;
            _placements.Add(placementId, new TrapPlacement(placementId, ownerId, kind, parentObjectId, TrapPlacementState.Arming));
            return placementId;
        }

        public bool TryGet(int placementId, out TrapPlacement placement)
        {
            return _placements.TryGetValue(placementId, out placement);
        }

        // 작동 준비 1초가 끝난 시점에 부른다 (후속 발동 판정 티켓). 이미 활성이면 무시(멱등).
        //
        // false는 "이미 활성"과 "기록이 사라짐"을 함께 뜻한다. 준비 타이머가 둘을 구분해야
        // 하면(회수·소멸로 사라진 함정의 타이머는 멈춰야 한다) 호출 전에 TryGet으로 존재를
        // 먼저 확인한다 — 장부는 상태만 알고 타이머는 갖지 않는다.
        public bool MarkArmed(int placementId)
        {
            if (!_placements.TryGetValue(placementId, out TrapPlacement placement)
                || placement.State == TrapPlacementState.Active)
            {
                return false;
            }
            _placements[placementId] = placement.WithState(TrapPlacementState.Active);
            return true;
        }

        // 앞 국면이 열린 순간에 부른다. 이 시각이 지나야 다시 열린다 — 남은 시간을 세는
        // 타이머 대신 시각 하나로 대신한다.
        public bool MarkRearming(int placementId, float atSeconds)
        {
            if (!_placements.TryGetValue(placementId, out TrapPlacement placement))
            {
                return false;
            }
            _placements[placementId] = placement.WithRearmAt(atSeconds);
            return true;
        }

        // 앞 국면이 열릴 때마다 한 번. 올린 뒤의 횟수를 돌려준다(기록이 없으면 0).
        public int MarkActivated(int placementId)
        {
            if (!_placements.TryGetValue(placementId, out TrapPlacement placement))
            {
                return 0;
            }
            int next = placement.ActivationCount + 1;
            _placements[placementId] = placement.WithActivationCount(next);
            return next;
        }

        // 회수 완료·발동 소모·부모 오브젝트 소멸의 공통 출구. 없는 기록의 제거는 무시(멱등).
        public bool Remove(int placementId) => _placements.Remove(placementId);
    }
}
