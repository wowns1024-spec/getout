using System;
using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 일반 장비 인벤토리 장부 — 누가 무엇을 들고 있고 바닥에 무엇이 떨어져 있는가.
    //
    // "일반 장비 인벤토리는 2칸으로 시작한다" / "역할별 기본 무기인 마취총 또는
    // 테이저건도 일반 장비 인벤토리 2칸 중 한 칸을 차지한다" — 자유 칸은 하나다.
    // 획득·드롭·전달은 돈보따리와 같은 즉시형이고 동시 요청의 중재도 같은 문법이다:
    // 두 번째 요청은 이미 바닥에서 사라진 아이템을 만나 거부된다.
    //
    // 케이블타이는 일반 2칸이 아니라 별도 전용 슬롯에 중첩한다(최대 4). 원문 "한 슬롯"의
    // 위치가 명시돼 있지 않아 함정·돈보따리와 같은 전용 슬롯으로 해석했다 — 일반 칸
    // 해석이면 기본 무기 고정 점유와 자동 교환 탓에 근접 무기와 양립할 수 없다.
    // 원문 보완 제안은 팀 확인 대기.
    //
    // 무기 사용(발사·피해·넉백·쿨다운 값)은 Player 층의 일이다. 이 장부는 인스턴스
    // identity(ItemId)를 유지해 "쿨다운·탄약이 인스턴스에 남는다"를 성립시키고,
    // 규칙 층에는 EquipmentFlags 보유 비트를 공급한다 — 어댑터 BuildSnapshot의
    // EquipmentFlags.None 스텁이 GetEquipmentFlags로 교체된다.
    //
    // 일반 장비의 자발적 드롭은 TryDrop 하나로 받는다 — 원문이 별도 티켓으로 미뤘던
    // "가위 전달·자동 교환을 제외한 일반 장비의 자발적 드롭"의 확장이고, 가위 드롭도
    // 같은 입구로 수렴한다(차단 조건이 동일 세트라 전용 메서드가 필요 없다).
    public sealed class EquipmentInventory
    {
        private struct RepickupBan
        {
            public int DropperId;
            public float BlockedUntil;
        }

        private readonly RestraintLedger _restraints;
        private readonly MoneyBagLedger _moneyBag;
        private readonly CarSeats _carSeats;
        private readonly EquipmentInventorySettings _settings;

        private readonly Dictionary<int, EquipmentItem> _ground = new Dictionary<int, EquipmentItem>();
        private readonly Dictionary<int, List<EquipmentItem>> _carried = new Dictionary<int, List<EquipmentItem>>();
        private readonly Dictionary<int, int> _cableTies = new Dictionary<int, int>();
        // 재획득 금지는 "떨어뜨린 그 사람"에게 걸린 시한이다 (돈보따리와 같은 문법 —
        // 다음 드롭이 기록을 덮어쓰고, 그 전에는 시각 비교로 자연히 만료된다).
        // 다른 플레이어가 주워 가도 기록을 지우지 않는다 — 지우면 우회 경로가 열린다.
        private readonly Dictionary<int, RepickupBan> _repickupBans = new Dictionary<int, RepickupBan>();
        private int _nextItemId = 1;

        public EquipmentInventory(
            RestraintLedger restraints,
            MoneyBagLedger moneyBag,
            CarSeats carSeats,
            EquipmentInventorySettings settings)
        {
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            if (carSeats == null)
            {
                throw new ArgumentNullException(nameof(carSeats));
            }
            // default 우회 방어 — 무엇이 초기화됨인지는 설정 struct가 답한다 (SettingsGuard)
            SettingsGuard.ThrowIfDefault(in settings, nameof(settings));
            _restraints = restraints;
            _moneyBag = moneyBag;
            _carSeats = carSeats;
            _settings = settings;
        }

        // 맵 배치용 아이템 발급 — 스폰 지점 선정은 Level 층의 일이고 장부는 실물만 만든다.
        // 기본 지급 무기는 이 입구로 만들지 않는다(GrantBasicWeapon) — 여기서 만든
        // 마취총·테이저건은 "역할 제한 없는 일반 장비"인 맵 획득판이다.
        public EquipmentItem CreateGroundItem(EquipmentKind kind)
        {
            if (kind == EquipmentKind.Lockpick)
            {
                // 락픽은 게임에서 제외됐다 — 금고 단계 생략은 빠루가 담당한다.
                // 유일한 발급 입구가 여기이므로, 여기서 막히면 락픽은 세계에 존재할 수 없다.
                throw new ArgumentException("락픽은 제외된 장비다 — 발급 배선 오류.", nameof(kind));
            }
            EquipmentItem item = new EquipmentItem(_nextItemId++, kind, false);
            _ground[item.ItemId] = item;
            return item;
        }

        // 경기 시작 시 역할별 기본 무기 지급. "기본 무기가 일반 장비 슬롯 한 칸을
        // 고정으로 차지하므로" 지급 즉시 자유 칸이 하나 줄어든다.
        public EquipmentItem GrantBasicWeapon(int actorId, EquipmentKind kind)
        {
            if (kind != EquipmentKind.TranquilizerGun && kind != EquipmentKind.TaserGun)
            {
                throw new ArgumentException("기본 무기는 마취총 또는 테이저건이다 — 지급 배선 오류.", nameof(kind));
            }
            List<EquipmentItem> carried = CarriedOf(actorId);
            for (int i = 0; i < carried.Count; i++)
            {
                if (carried[i].IsBasicIssue)
                {
                    throw new InvalidOperationException("기본 무기는 한 번만 지급한다 — 중복 지급 배선 오류.");
                }
            }
            if (carried.Count >= _settings.GeneralSlots)
            {
                throw new InvalidOperationException("기본 무기를 넣을 칸이 없다 — 지급은 경기 시작 시가 전제다.");
            }
            EquipmentItem item = new EquipmentItem(_nextItemId++, kind, true);
            carried.Add(item);
            return item;
        }

        // <b>준비 시간 케이블타이 기본 지급</b>(사용자 확정 2026-09-21 "집주인 존나 약함 — 케이블타이
        // 기본 2개 받고 시작"). 실물을 줍는 경로를 거치지 않고 묶음 수만 올린다 — 맵 스폰과 같은
        // 자원이라 최대 중첩은 그대로 지킨다.
        //
        // 반환값은 실제로 올라간 수. 한도에 걸려 덜 들어가면 호출자가 기록을 남길 수 있게 한다.
        public int GrantCableTies(int actorId, int count)
        {
            if (count <= 0)
            {
                return 0;
            }
            int have = CableTieCount(actorId);
            int want = have + count;
            int capped = want > _settings.CableTieMaxStack ? _settings.CableTieMaxStack : want;
            if (capped == have)
            {
                return 0;
            }
            _cableTies[actorId] = capped;
            return capped - have;
        }

        // 즉시형 획득. 승인되면 그 자리에서 아이템이 손에 들어온다.
        //
        // hasValidDropSurface는 바깥(맵 층)이 잰 사실이다 — "기존 장비를 떨어뜨릴 수
        // 있는 유효 표면이 없으면 새 장비 획득과 자동 교환 요청을 모두 거부한다".
        // 빈 칸이 있어 교환이 일어나지 않는 획득에는 쓰이지 않는다.
        public EquipmentPickupResult TryPickUp(in ActorSnapshot actor, int itemId, bool hasValidDropSurface)
        {
            // 동시 요청의 두 번째는 이미 사라진 아이템을 만난다 (돈보따리 획득과 같은 선점 구조).
            if (!_ground.TryGetValue(itemId, out EquipmentItem item))
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.ItemNotOnGround);
            }

            // "수면, 테이저건 행동 불가, 체력 소진 기절, 케이블타이 속박, 자동차 탑승 중인
            //  캐릭터는 일반 장비를 획득하거나 자동 교환할 수 없다."
            // 전용 슬롯인 케이블타이의 획득에도 같은 차단을 적용한다 — 원문이 전용 슬롯
            // 획득 차단을 따로 적지 않지만, 상태이상 중 이것만 열릴 이유가 없다.
            if (actor.IsIncapacitated)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.ActorIncapacitated);
            }
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.ActorRestrained);
            }
            if (_carSeats.IsAboard(actor.ActorId))
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.AboardCar);
            }
            // "돈보따리를 소지한 캐릭터는 일반 장비를 새로 획득하거나 자동 교환할 수 없다."
            if (_moneyBag.CarrierId == actor.ActorId)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.CarryingMoneyBag);
            }
            // "바닥에 떨어진 역할 전용 장비도 원래 역할 제한을 유지하며 상대 역할은
            //  줍거나 옮기거나 사용할 수 없다."
            if (!IsRoleAllowed(item.Kind, actor.Role))
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.WrongRole);
            }
            if (actor.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.TooFar);
            }
            // "생성 위치를 다른 플레이어가 몸으로 막더라도 ... 유효 거리와 환경 장애물
            //  기준의 시야 조건을 만족하면 획득할 수 있다. 획득 시야 검사에서는 플레이어
            //  충돌체를 제외한다" — 시야는 시작 전용 공통 검사. 즉시형이라 사유를 옮겨 적는다.
            if (CommonBeginChecks.CheckLineOfSight(in actor) != HoldDenyReason.None)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.NoLineOfSight);
            }
            // "자동 교환으로 장비를 떨어뜨린 플레이어는 정확히 0.5초 동안 해당 장비를
            //  다시 획득할 수 없다. 다른 유효 플레이어의 획득은 막지 않는다" —
            // 정확히 0.5초가 지난 시점은 허용한다(금지는 그 앞까지).
            if (_repickupBans.TryGetValue(itemId, out RepickupBan ban)
                && ban.DropperId == actor.ActorId
                && actor.MatchElapsedSeconds < ban.BlockedUntil)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.RepickupBlocked);
            }

            if (item.Kind == EquipmentKind.CableTie)
            {
                // "집주인이 케이블타이 묶음을 이미 소지하고 있으면 새 케이블타이를 같은
                //  슬롯에 자동 중첩한다." / "묶음이 최대 수량 4개에 도달하면 추가 케이블타이
                //  획득을 거부하며 다른 장비와 자동 교환하지 않는다."
                int count = CableTieCount(actor.ActorId);
                if (count >= _settings.CableTieMaxStack)
                {
                    return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.CableTieStackFull);
                }
                _ground.Remove(itemId);
                _cableTies[actor.ActorId] = count + 1;
                return EquipmentPickupResult.Allow();
            }

            List<EquipmentItem> carried = CarriedOf(actor.ActorId);
            if (carried.Count < _settings.GeneralSlots)
            {
                _ground.Remove(itemId);
                carried.Add(item);
                return EquipmentPickupResult.Allow();
            }

            // "인벤토리에 빈 칸이 없는 상태에서 새 일반 장비를 획득하면 교환 가능한 기존
            //  일반 장비를 자동으로 떨어뜨리고 새 장비가 해당 슬롯을 차지한다. 기본 무기는
            //  선택 여부와 관계없이 자동 교환 대상에서 제외한다." — 자유 칸이 하나라
            // 교환 후보는 실제로 하나다(기본 무기 아닌 첫 항목).
            int exchangeIndex = -1;
            for (int i = 0; i < carried.Count; i++)
            {
                if (!carried[i].IsBasicIssue)
                {
                    exchangeIndex = i;
                    break;
                }
            }
            if (exchangeIndex < 0)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.NoExchangeableItem);
            }
            if (!hasValidDropSurface)
            {
                return EquipmentPickupResult.Deny(EquipmentPickupDenyReason.NoDropSurface);
            }

            EquipmentItem dropped = carried[exchangeIndex];
            carried.RemoveAt(exchangeIndex);
            _ground[dropped.ItemId] = dropped;
            _repickupBans[dropped.ItemId] = new RepickupBan
            {
                DropperId = actor.ActorId,
                BlockedUntil = actor.MatchElapsedSeconds + _settings.RepickupBlockSeconds,
            };
            _ground.Remove(itemId);
            carried.Add(item);
            return EquipmentPickupResult.Allow(dropped.ItemId);
        }

        // 일반 장비 자발적 드롭 — 가위 조항("가위를 가진 자유로운 도둑은 가위를 자발적으로
        // 바닥에 내려놓거나 다른 자유로운 도둑에게 건넬 수 있다. 드롭과 전달은 Host가
        // 소유권, 거리, 대상 상태를 검증한다")을 일반 장비 전체로 확장한 입구다 —
        // 원문이 별도 티켓으로 미룬 "가위 전달·자동 교환을 제외한 일반 장비의 자발적 드롭".
        //
        // 대상은 일반 칸의 장비뿐이다. 기본 무기는 IndexOfKind가 건너뛰어 NotCarrying으로
        // 떨어지고("기본 무기는 자발적으로 바닥에 내려놓거나 다른 플레이어에게 전달할 수
        // 없으며"), 케이블타이는 일반 칸에 존재하지 않아 같은 사유로 떨어진다(전용 슬롯의
        // 드롭은 이 확장의 범위 밖).
        //
        // 재획득 금지는 걸지 않는다 — 원문이 그 금지를 자동 교환 드롭에만 건다.
        public EquipmentDropResult TryDrop(in ActorSnapshot actor, EquipmentKind kind, bool hasValidGroundSpot)
        {
            List<EquipmentItem> carried = CarriedOf(actor.ActorId);
            int index = IndexOfKind(carried, kind);
            if (index < 0)
            {
                return EquipmentDropResult.Deny(EquipmentDropDenyReason.NotCarrying);
            }
            if (actor.IsIncapacitated)
            {
                return EquipmentDropResult.Deny(EquipmentDropDenyReason.ActorIncapacitated);
            }
            if (_restraints.IsRestrained(actor.ActorId))
            {
                return EquipmentDropResult.Deny(EquipmentDropDenyReason.ActorRestrained);
            }
            // 차 안에서 바닥 드롭은 성립하지 않는다 — 어댑터의 유효 표면 측정에 맡기지
            // 않고 코어가 명시한다(관례 의존 제거).
            if (_carSeats.IsAboard(actor.ActorId))
            {
                return EquipmentDropResult.Deny(EquipmentDropDenyReason.AboardCar);
            }
            if (!hasValidGroundSpot)
            {
                return EquipmentDropResult.Deny(EquipmentDropDenyReason.NoValidGround);
            }

            EquipmentItem item = carried[index];
            carried.RemoveAt(index);
            _ground[item.ItemId] = item;
            return EquipmentDropResult.Allow(item.ItemId);
        }

        // 가위 전달. 받는 쪽까지의 거리는 주는 쪽 스냅샷의 DistanceToTarget으로 들어온다
        // (어댑터 계약 — 대상이 플레이어인 기믹의 공통 문법).
        public EquipmentTransferResult TryTransferScissors(in ActorSnapshot giver, in ActorSnapshot receiver)
        {
            List<EquipmentItem> giverCarried = CarriedOf(giver.ActorId);
            int index = IndexOfKind(giverCarried, EquipmentKind.Scissors);
            if (index < 0)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.NotCarrying);
            }
            if (receiver.ActorId == giver.ActorId)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.ReceiverIsSelf);
            }
            if (giver.IsIncapacitated)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.GiverIncapacitated);
            }
            if (_restraints.IsRestrained(giver.ActorId))
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.GiverRestrained);
            }
            // "집주인은 가위를 줍거나 옮기거나 사용할 수 없다" — 받는 쪽도 도둑이어야 한다.
            if (receiver.Role != PlayerRole.Thief)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.ReceiverNotThief);
            }
            if (receiver.IsIncapacitated)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.ReceiverIncapacitated);
            }
            if (_restraints.IsRestrained(receiver.ActorId))
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.ReceiverRestrained);
            }
            if (giver.DistanceToTarget > _settings.MaxInteractDistance)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.TooFar);
            }
            // 받는 쪽 빈 칸이 없으면 거부한다 — 자동 교환은 "획득" 규칙이라 전달에
            // 적용하지 않는다 (원문 미명시 지점, 받는 쪽 장비를 임의로 떨어뜨리지 않는다).
            List<EquipmentItem> receiverCarried = CarriedOf(receiver.ActorId);
            if (receiverCarried.Count >= _settings.GeneralSlots)
            {
                return EquipmentTransferResult.Deny(EquipmentTransferDenyReason.ReceiverInventoryFull);
            }

            EquipmentItem item = giverCarried[index];
            giverCarried.RemoveAt(index);
            receiverCarried.Add(item);
            return EquipmentTransferResult.Allow(item.ItemId);
        }

        // 소모 통보 입구. 규칙 쪽 완료 확정(케이블타이 TryCompleteRestrain·빠루
        // TryCompleteUse의 반환값 true)을 받은 어댑터가 부른다.
        // false = 보유가 없어 소모할 것이 없음 — 어댑터 배선이 어긋난 신호다.
        public bool TryConsume(int actorId, EquipmentKind kind)
        {
            switch (kind)
            {
                case EquipmentKind.Crowbar:
                case EquipmentKind.Lockpick:
                {
                    // "사용이 확정되면 아이템을 소모하고" — 인스턴스가 파괴된다.
                    List<EquipmentItem> carried = CarriedOf(actorId);
                    int index = IndexOfKind(carried, kind);
                    if (index < 0)
                    {
                        return false;
                    }
                    carried.RemoveAt(index);
                    return true;
                }
                case EquipmentKind.CableTie:
                {
                    // "케이블타이 적용을 완료하면 보유 수량 1개를 소모한다."
                    int count = CableTieCount(actorId);
                    if (count <= 0)
                    {
                        return false;
                    }
                    if (count == 1)
                    {
                        _cableTies.Remove(actorId);
                    }
                    else
                    {
                        _cableTies[actorId] = count - 1;
                    }
                    return true;
                }
                default:
                    // "가위는 사용해도 소모되거나 내구도가 감소하지 않으며" — 무소모·비소모형
                    // 장비의 소모 통보는 배선 오류이므로 조용히 넘기지 않는다.
                    throw new ArgumentException("소모형 장비가 아니다 — 소모 통보 배선 오류.", nameof(kind));
            }
        }

        // 규칙 층(ActorSnapshot.Equipment)에 공급하는 보유 비트.
        public EquipmentFlags GetEquipmentFlags(int actorId)
        {
            EquipmentFlags flags = EquipmentFlags.None;
            if (_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                for (int i = 0; i < carried.Count; i++)
                {
                    switch (carried[i].Kind)
                    {
                        case EquipmentKind.Scissors:
                            flags |= EquipmentFlags.Scissors;
                            break;
                        case EquipmentKind.Crowbar:
                            flags |= EquipmentFlags.Crowbar;
                            break;
                        case EquipmentKind.Lockpick:
                            flags |= EquipmentFlags.Lockpick;
                            break;
                    }
                }
            }
            if (CableTieCount(actorId) > 0)
            {
                flags |= EquipmentFlags.CableTie;
            }
            return flags;
        }

        // 연결 해제 시 호출한다. 기본 무기를 제외한 소지 장비 전부를 바닥에 떨어뜨린다 —
        // 가위·빠루 같은 진행 수단이 이탈자와 함께 판에서 소멸하면 남은 인원의 승리 루트가
        // 사라질 수 있다. 원문 "가위를 바닥에 떨어뜨리지 않고 해당 플레이어와 함께 경기에서
        // 제거한다"의 개정 방향이며 팀 확인 대기.
        //
        // 기본 무기는 역할 지급품이라 플레이어와 함께 제거한다. 케이블타이는 묶음이 소지
        // 상태의 개념이라 보유 수량만큼 바닥 실물을 새로 발급한다. 재획득 금지는 걸지
        // 않는다 — 원문이 그 금지를 자동 교환 드롭에만 건다.
        //
        // 반환 = 바닥에 떨어진 실물 목록(없으면 빈 목록). 어댑터가 이탈 위치에 실물을
        // 스폰하는 데 쓴다 — 지점 선정은 맵 층의 일이고 장부는 사실만 기록한다.
        public List<EquipmentItem> RemoveActor(int actorId) => RemoveActor(actorId, dropToGround: true);

        // dropToGround가 거짓이면 장비는 바닥 기록 없이 소멸한다 — 이탈자의 마지막 위치를
        // 알 수 없어 실물을 놓을 자리가 없는 경우다. 실물 없는 바닥 기록은 "보이지 않는데
        // 주울 수 있는" 유령 장비가 되므로 장부에도 남기지 않는다.
        public List<EquipmentItem> RemoveActor(int actorId, bool dropToGround)
        {
            List<EquipmentItem> dropped = new List<EquipmentItem>();
            if (_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                for (int i = 0; i < carried.Count; i++)
                {
                    if (carried[i].IsBasicIssue)
                    {
                        continue;
                    }
                    if (dropToGround)
                    {
                        _ground[carried[i].ItemId] = carried[i];
                    }
                    dropped.Add(carried[i]);
                }
                _carried.Remove(actorId);
            }
            if (_cableTies.TryGetValue(actorId, out int tieCount))
            {
                for (int i = 0; i < tieCount; i++)
                {
                    EquipmentItem tie = new EquipmentItem(_nextItemId++, EquipmentKind.CableTie, false);
                    if (dropToGround)
                    {
                        _ground[tie.ItemId] = tie;
                    }
                    dropped.Add(tie);
                }
                _cableTies.Remove(actorId);
            }
            return dropped;
        }

        // <b>기본 무기만 거둔다</b> — 역할이 바뀌어 다른 총으로 바꿔 줄 때 쓴다.
        //
        // 예전에는 RemoveActor(dropToGround: false)로 비웠는데, 그것은 <b>가방을 통째로</b>
        // 비운다(_carried.Remove). 그래서 대기방에서 주워 든 근접 무기가 바닥 기록도 없이
        // 사라졌다(사용자 신고 2026-09-21 "줍고 버리면 그 아이템은 사라진다"). 지급품만
        // 거둬야 주운 것이 손에 남는다.
        //
        // 참 = 실제로 거둔 것이 있었다. 거짓이면 애초에 지급품이 없었다는 뜻이라 그대로
        // 지급하면 된다.
        public bool RemoveBasicWeapon(int actorId)
        {
            if (!_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                return false;
            }
            for (int i = 0; i < carried.Count; i++)
            {
                if (!carried[i].IsBasicIssue)
                {
                    continue;
                }
                carried.RemoveAt(i);
                return true;
            }
            return false;
        }

        public bool TryGetGroundItem(int itemId, out EquipmentItem item) => _ground.TryGetValue(itemId, out item);

        public int CableTieCount(int actorId) => _cableTies.TryGetValue(actorId, out int count) ? count : 0;

        public bool Carries(int actorId, EquipmentKind kind) =>
            _carried.TryGetValue(actorId, out List<EquipmentItem> carried) && IndexOfKind(carried, kind) >= 0;

        public bool HasFreeGeneralSlot(int actorId) =>
            !_carried.TryGetValue(actorId, out List<EquipmentItem> carried) || carried.Count < _settings.GeneralSlots;

        // 드롭 키 한 번에 내려놓을 일반 장비 — 기본 무기를 뺀 일반 칸의 것. 자유 칸이
        // 하나뿐이라 후보는 최대 하나다("기본 무기가 일반 장비 슬롯 한 칸을 고정으로
        // 차지하므로 … 자유롭게 획득·교환할 수 있는 일반 장비 공간은 한 칸이다").
        // 입력 해석이 종류를 고르지 않고 이걸로 묻는다 — 종류 선택 UI 없이 Q 한 번이면 된다.
        // 기본 지급 무기(마취총·테이저건). 지급 전·이탈 뒤면 거짓.
        public bool TryGetBasicWeapon(int actorId, out EquipmentItem item)
        {
            if (_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                for (int i = 0; i < carried.Count; i++)
                {
                    if (carried[i].IsBasicIssue)
                    {
                        item = carried[i];
                        return true;
                    }
                }
            }
            item = default;
            return false;
        }

        // 자유 칸의 것(기본 무기 제외). 좌클릭이 쓸 무기는 손(HandSlot) 기준으로 HandSelection이 고른다.
        public bool TryGetDroppableItem(int actorId, out EquipmentItem item)
        {
            if (_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                for (int i = 0; i < carried.Count; i++)
                {
                    if (!carried[i].IsBasicIssue)
                    {
                        item = carried[i];
                        return true;
                    }
                }
            }
            item = default;
            return false;
        }

        // 역할 전용 표 — 획득 판정과 릴레이 후보 컷(NetworkGroundItemAuthority.IsCandidateFor)이 같은 표를 본다.
        public static bool IsRoleAllowed(EquipmentKind kind, PlayerRole role)
        {
            switch (kind)
            {
                case EquipmentKind.Scissors:
                case EquipmentKind.Crowbar:
                case EquipmentKind.Lockpick:
                    // "가위는 도둑 전용 일반 장비" / "빠루와 락픽은 도둑 전용 장비다."
                    return role == PlayerRole.Thief;
                case EquipmentKind.CableTie:
                    // "케이블타이는 집주인만 사용할 수 있으며."
                    return role == PlayerRole.Homeowner;
                default:
                    // 프라이팬·야구방망이는 "양쪽 역할이 획득·이동·사용할 수 있는 공용 장비",
                    // 맵 획득 마취총·테이저건은 "역할 제한 없는 일반 장비".
                    return true;
            }
        }

        private List<EquipmentItem> CarriedOf(int actorId)
        {
            if (!_carried.TryGetValue(actorId, out List<EquipmentItem> carried))
            {
                carried = new List<EquipmentItem>();
                _carried[actorId] = carried;
            }
            return carried;
        }

        private static int IndexOfKind(List<EquipmentItem> carried, EquipmentKind kind)
        {
            for (int i = 0; i < carried.Count; i++)
            {
                if (carried[i].Kind == kind && !carried[i].IsBasicIssue)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
