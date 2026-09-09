using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 문 상태 장부와 여닫기 판정 — 어느 문이 열려 있는가.
    //
    // 원문은 문이 움직인다는 것을 전제하지만("문이나 움직일 수 있는 가구에 설치한 함정은
    // 해당 오브젝트에 종속되어 위치와 회전을 함께 따른다") 여닫기 자체의 규칙은 적지
    // 않았다. 이 공백을 메우는 신설 규칙이다 — 즉시형(E 한 번에 열림/닫힘), 잠금 없음,
    // 역할 제한 없음. 원문 보완 제안은 팀 확인 대기.
    //
    // 요청은 토글이 아니라 목표 상태(열기/닫기)다 — 같은 틱에 두 명이 같은 문을 조작하면
    // 첫 요청이 상태를 바꾸고 두 번째는 이미 도달한 상태를 만나 거부된다(돈보따리 획득과
    // 같은 선점 문법). 토글로 받으면 두 번째 요청이 문을 도로 되돌린다.
    //
    // 문 실물의 회전·애니메이션은 판정과 분리된 연출이고, 상태 복제는 어댑터 몫이다.
    // 문에 붙은 함정은 이 장부와 무관하다 — 종속 이동·발동은 함정 절이 이미 정한다.
    public sealed class DoorLedger
    {
        private readonly RestraintLedger _restraints;
        private readonly CarSeats _carSeats;
        private readonly DoorSettings _settings;

        private readonly Dictionary<int, bool> _openStates = new Dictionary<int, bool>();

        public DoorLedger(RestraintLedger restraints, CarSeats carSeats, DoorSettings settings)
        {
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            if (carSeats == null)
            {
                throw new ArgumentNullException(nameof(carSeats));
            }
            // default 우회 방어 — 무엇이 초기화됨인지는 설정 struct가 답한다 (SettingsGuard)
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _restraints = restraints;
            _carSeats = carSeats;
            _settings = settings;
        }

        // 맵의 문을 장부에 올린다 — 어느 오브젝트가 문인지는 맵 층이 안다.
        // 같은 id의 중복 등록은 배선 오류다.
        public void Register(int doorId, bool startsOpen = false)
        {
            if (_openStates.ContainsKey(doorId))
            {
                throw new InvalidOperationException("이미 등록된 문이다 — 등록 배선 오류.");
            }
            _openStates[doorId] = startsOpen;
        }

        public bool IsOpen(int doorId)
        {
            if (!_openStates.TryGetValue(doorId, out bool open))
            {
                throw new InvalidOperationException("등록되지 않은 문이다 — 등록 배선 오류.");
            }
            return open;
        }

        // 즉시형 여닫기. 승인되면 그 자리에서 문 상태가 바뀐다.
        //
        // wantOpen = 요청자가 도달시키려는 상태. 미등록 문은 던진다 — 트리거를 보고한
        // 문이 장부에 없다면 등록 배선이 어긋난 것이고, 조용히 무시하면 열리지 않는
        // 유령 문이 남는다(함정 카탈로그와 같은 판별 기준).
        public DoorOperationResult TryOperate(in ActorSnapshot actor, int doorId, bool wantOpen)
        {
            if (!_openStates.TryGetValue(doorId, out bool isOpen))
            {
                throw new InvalidOperationException("등록되지 않은 문이다 — 등록 배선 오류.");
            }
            // 동시 요청의 두 번째는 이미 도달한 상태를 만난다.
            if (isOpen == wantOpen)
            {
                return DoorOperationResult.Deny(wantOpen
                    ? DoorOperationDenyReason.AlreadyOpen
                    : DoorOperationDenyReason.AlreadyClosed);
            }
            // 상호작용 차단 목록("이동, 공격, 장비 사용, 상호작용") — 문 여닫기는 배우의
            // 행위이므로 함정 발동과 달리 상태이상·속박이 막는다.
            if (actor.IsIncapacitated)
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.ActorIncapacitated);
            }
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.ActorRestrained);
            }
            if (_carSeats.IsAboard(actor.ActorId))
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.AboardCar);
            }
            // 준비 시간에는 도둑이 문을 못 연다 — 준비 구역에서 침입 경로를 고르는 시간이지 침입
            // 시간이 아니다(사용자 확정 2026-09-04). 집주인은 준비 시간에 집 안을 오가며 파밍하므로 예외.
            if (actor.Role == PlayerRole.Thief && actor.MatchElapsedSeconds < 0f)
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.PreparationLocked);
            }
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.TooFar);
            }
            // 시야는 시작 전용 공통 검사(플레이어 충돌체 제외 환경 장애물) — 벽 너머
            // 여닫기를 막는다. 즉시형이라 사유를 옮겨 적는다.
            if (CommonBeginChecks.CheckLineOfSight(in actor) != HoldDenyReason.None)
            {
                return DoorOperationResult.Deny(DoorOperationDenyReason.NoLineOfSight);
            }

            _openStates[doorId] = wantOpen;
            return DoorOperationResult.Allow(wantOpen);
        }
    }
}
